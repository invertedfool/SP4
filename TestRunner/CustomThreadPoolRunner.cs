using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using TestLibrary;

namespace TestRunner
{
    public class CustomThreadPoolRunner
    {
        private int _passed, _failed, _skipped;
        private readonly object _consoleLock = new object();
        private readonly List<string> _logs = new List<string>();
        private int _eventsCount = 0;

        public void RunTests(Assembly assembly)
        {
            Console.WriteLine("╔══════════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║   ЛАБОРАТОРНАЯ РАБОТА 4 - РАСШИРЕННЫЙ TEST FRAMEWORK             ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════════════╝\n");

            DemonstrateFiltering(assembly);
            
            Console.WriteLine("\n" + new string('═', 70) + "\n");
            
            RunWithEvents(assembly);
        }

        private void DemonstrateFiltering(Assembly assembly)
        {
            Console.WriteLine("═══ ДЕМОНСТРАЦИЯ ФИЛЬТРАЦИИ ТЕСТОВ ═══\n");

            var allMethods = GetAllTestMethods(assembly);
            Console.WriteLine($"Всего тестов найдено: {allMethods.Count}");

            var mathTests = FilterTests(allMethods, TestFilter.ByCategory("Math"));
            Console.WriteLine($"  Категория 'Math': {mathTests.Count} тестов");

            var aliceTests = FilterTests(allMethods, TestFilter.ByAuthor("Alice"));
            Console.WriteLine($"  Автор 'Alice': {aliceTests.Count} тестов");
            var highPriorityTests = FilterTests(allMethods, TestFilter.ByPriority(1, 2));
            Console.WriteLine($"  Приоритет 1-2: {highPriorityTests.Count} тестов");

            var mathAliceTests = FilterTests(allMethods, 
                TestFilter.And(TestFilter.ByCategory("Math"), TestFilter.ByAuthor("Alice")));
            Console.WriteLine($"  Math + Alice: {mathAliceTests.Count} тестов");

            var nonGeneratedTests = FilterTests(allMethods, 
                TestFilter.Not(TestFilter.ByCategory("Generated")));
            Console.WriteLine($"  НЕ Generated: {nonGeneratedTests.Count} тестов");
        }

        private void RunWithEvents(Assembly assembly)
        {
            Console.WriteLine("═══ ЗАПУСК С ПОДПИСКОЙ НА СОБЫТИЯ ═══\n");

            var config = new ThreadPoolConfig
            {
                MinThreads = 2,
                MaxThreads = 10,
                IdleTimeoutMs = 5000,
                QueueThreshold = 3,
                HangTimeoutMs = 30000
            };

            var testMethods = GetAllTestMethods(assembly);
            const int minRuns = 50;
            int totalRuns = Math.Max(minRuns, testMethods.Count);

            using (var pool = new CustomThreadPool(
                config.MinThreads, 
                config.MaxThreads, 
                config.IdleTimeoutMs, 
                config.QueueThreshold,
                config.HangTimeoutMs))
            {

                pool.OnLog += (msg) => { lock (_consoleLock) { _logs.Add(msg); } };
                pool.OnThreadCreated += (count) => { LogEvent($"➕ Создан поток. Всего: {count}"); };
                pool.OnThreadTerminated += (count) => { LogEvent($"➖ Завершен поток. Осталось: {count}"); };
                pool.OnTaskQueued += (queueSize) => { /* skip */ };
                pool.OnTaskStarted += (active) => { /* skip */ };
                pool.OnTaskCompleted += (active) => { /* skip */ };
                pool.OnThreadHung += (name) => { LogEvent($"⚠️  Поток завис: {name}"); };
                pool.OnPoolShutdown += () => { LogEvent("🛑 Пул завершается"); };

                var sw = Stopwatch.StartNew();
                var scenario = LoadScenario.CreateUnevenLoadScenario();
                
                int runCount = 0;
                foreach (var phase in scenario)
                {
                    for (int i = 0; i < phase.TaskCount && runCount < totalRuns; i++)
                    {
                        var testMethod = testMethods[runCount % testMethods.Count];
                        int currentRun = ++runCount;
                        pool.QueueTask(() => RunTestMethod(testMethod, currentRun));
                    }

                    Thread.Sleep(phase.DelayMs);
                    WriteToConsole($"[{DateTime.Now:HH:mm:ss}] {phase.Description}");
                    WriteToConsole($"  {pool.GetStats()}");
                }

                while (runCount < minRuns)
                {
                    var testMethod = testMethods[runCount % testMethods.Count];
                    int currentRun = ++runCount;
                    pool.QueueTask(() => RunTestMethod(testMethod, currentRun));
                }

                WriteToConsole($"\n⏳ Ожидание завершения всех тестов...");
                pool.WaitForCompletion();
                
                sw.Stop();

                WriteToConsole($"\n✓ Все тесты выполнены за {sw.Elapsed.TotalSeconds:F2} сек");
                WriteToConsole($"\n╔══════════════════════════════════════════════════════════════════╗");
                WriteToConsole($"║              ПОДТВЕРЖДЕНИЕ: ВЫПОЛНЕНО {runCount,3} ЗАПУСКОВ              ║");
                WriteToConsole($"╚══════════════════════════════════════════════════════════════════╝");
            }

            PrintSummary();
            PrintEventStats();
        }

        private List<MethodInfo> FilterTests(List<MethodInfo> methods, TestFilter.FilterDelegate filter)
        {
            return methods.Where(m =>
            {
                var attr = m.GetCustomAttribute<TestMethodAttribute>();
                return attr != null && filter(m, attr);
            }).ToList();
        }

        private List<MethodInfo> GetAllTestMethods(Assembly assembly)
        {
            var methods = new List<MethodInfo>();
            var testClasses = assembly.GetTypes()
                .Where(t => t.GetCustomAttribute<TestClassAttribute>() != null);

            foreach (var cls in testClasses)
            {
                var classMethods = cls.GetMethods()
                    .Where(m => m.GetCustomAttribute<TestMethodAttribute>() != null ||
                               m.GetCustomAttribute<AsyncTestMethodAttribute>() != null)
                    .ToList();

                methods.AddRange(classMethods);
            }

            return methods;
        }

        private void RunTestMethod(MethodInfo method, int runNumber)
        {
            var testAttr = method.GetCustomAttribute<TestMethodAttribute>();
            
            if (testAttr?.Skip == true)
            {
                Interlocked.Increment(ref _skipped);
                WriteToConsole($"  Тест #{runNumber}: {method.Name} - ПРОПУЩЕН ({testAttr.SkipReason})");
                return;
            }

            var timeout = testAttr?.TimeoutMs ?? 30000;
            var testName = $"{method.DeclaringType.Name}.{method.Name}";

            try
            {
                var instance = Activator.CreateInstance(method.DeclaringType);
                Setup(instance);

                bool testPassed = false;
                Exception testException = null;

                var testTask = new Thread(() =>
                {
                    try
                    {
                        var testData = method.GetCustomAttributes<TestDataAttribute>();
                        if (testData.Any())
                        {
                            foreach (var data in testData)
                                method.Invoke(instance, data.Parameters);
                        }
                        else
                        {
                            method.Invoke(instance, null);
                        }
                        testPassed = true;
                    }
                    catch (ThreadInterruptedException) { }
                    catch (Exception ex) { testException = ex; }
                })
                {
                    IsBackground = true
                };

                testTask.Start();
                bool completed = testTask.Join(timeout);

                if (!completed)
                {
                    testTask.Interrupt();
                    Interlocked.Increment(ref _failed);
                    WriteToConsole($"  ⏱ Тест #{runNumber}: {testName} - ТАЙМАУТ (лимит: {timeout}ms)");
                    Teardown(instance);
                    return;
                }

                Teardown(instance);

                if (testException != null)
                    throw testException;

                if (testPassed)
                {
                    Interlocked.Increment(ref _passed);
                    WriteToConsole($"  ✓ Тест #{runNumber}: {method.Name} - ПРОШЕЛ");
                }
                else
                {
                    Interlocked.Increment(ref _failed);
                    WriteToConsole($"  ✗ Тест #{runNumber}: {method.Name} - НЕ ПРОШЕЛ");
                }
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref _failed);
                var errorMsg = ex.InnerException?.Message ?? ex.Message;
                WriteToConsole($"  ✗ Тест #{runNumber}: {testName} - ОШИБКА: {errorMsg}");
            }
        }

        private void Setup(object inst)
        {
            inst.GetType().GetMethods()
                .FirstOrDefault(m => m.GetCustomAttribute<SetupAttribute>() != null)
                ?.Invoke(inst, null);
        }

        private void Teardown(object inst)
        {
            try
            {
                inst.GetType().GetMethods()
                    .FirstOrDefault(m => m.GetCustomAttribute<TeardownAttribute>() != null)
                    ?.Invoke(inst, null);
            }
            catch { }
        }

        private void LogEvent(string message)
        {
            lock (_consoleLock)
            {
                _eventsCount++;
            }
        }

        private void WriteToConsole(string message)
        {
            lock (_consoleLock)
            {
                Console.WriteLine(message);
            }
        }

        private void PrintSummary()
        {
            Console.WriteLine("\n╔══════════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                          ИТОГИ                                   ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════════════╝");
            Console.WriteLine($"\n✓ Прошло:     {_passed}");
            Console.WriteLine($"✗ Не прошло:  {_failed}");
            Console.WriteLine($"⊘ Пропущено:  {_skipped}");
            Console.WriteLine($"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine($"  ВСЕГО:      {_passed + _failed + _skipped}");
        }

        private void PrintEventStats()
        {
            Console.WriteLine("\n╔══════════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                    СТАТИСТИКА СОБЫТИЙ                            ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════════════╝");
            Console.WriteLine($"\nСобытий пула потоков обработано: {_eventsCount}");
            Console.WriteLine("События отслеживали: создание/завершение потоков, зависание, завершение пула");
        }
    }
}
