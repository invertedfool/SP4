using System;
using System.Collections.Generic;
using System.Threading;

namespace TestLibrary
{

    public class ThreadPoolConfig
    {
        public int MinThreads { get; set; } = 2;
        public int MaxThreads { get; set; } = 10;
        public int IdleTimeoutMs { get; set; } = 5000;
        public int QueueThreshold { get; set; } = 3;
        public int HangTimeoutMs { get; set; } = 30000; 
    }

    public class LoadScenario
    {
        public enum LoadType
        {
            Idle,        
            Single,      
            Peak,        
            Normal       
        }

        public class Phase
        {
            public LoadType Type { get; set; }
            public int TaskCount { get; set; }
            public int DelayMs { get; set; }
            public string Description { get; set; }
        }


        public static List<Phase> CreateUnevenLoadScenario()
        {
            return new List<Phase>
            {
                new Phase 
                { 
                    Type = LoadType.Normal, 
                    TaskCount = 5, 
                    DelayMs = 100,
                    Description = "Разогрев: 5 задач"
                },

                new Phase 
                { 
                    Type = LoadType.Idle, 
                    TaskCount = 0, 
                    DelayMs = 6000,
                    Description = "Простой 6 сек (проверка адаптивного сжатия)"
                },

                new Phase 
                { 
                    Type = LoadType.Single, 
                    TaskCount = 1, 
                    DelayMs = 500,
                    Description = "Единичная задача"
                },
                new Phase 
                { 
                    Type = LoadType.Single, 
                    TaskCount = 1, 
                    DelayMs = 500,
                    Description = "Единичная задача"
                },

                new Phase 
                { 
                    Type = LoadType.Peak, 
                    TaskCount = 15, 
                    DelayMs = 50,
                    Description = "ПИК: 15 задач (динамическое масштабирование)"
                },

                new Phase 
                { 
                    Type = LoadType.Idle, 
                    TaskCount = 0, 
                    DelayMs = 3000,
                    Description = "Простой 3 сек"
                },

                new Phase 
                { 
                    Type = LoadType.Normal, 
                    TaskCount = 8, 
                    DelayMs = 100,
                    Description = "Обычная нагрузка: 8 задач"
                },

                new Phase 
                { 
                    Type = LoadType.Peak, 
                    TaskCount = 20, 
                    DelayMs = 50,
                    Description = "ПИК: 20 задач"
                },

                new Phase 
                { 
                    Type = LoadType.Normal, 
                    TaskCount = 3, 
                    DelayMs = 200,
                    Description = "Завершение: 3 задачи"
                }
            };
        }

        public static void ExecuteScenario(CustomThreadPool pool, List<Phase> scenario, Action<string> onLog)
        {
            int totalTasks = 0;

            foreach (var phase in scenario)
            {
                onLog($"\n▶ {phase.Description}");
                onLog($"  Перед фазой: {pool.GetStats()}");

                for (int i = 0; i < phase.TaskCount; i++)
                {
                    int taskId = ++totalTasks;
                    pool.QueueTask(() =>
                    {
                        Thread.Sleep(Random.Shared.Next(100, 500));
                    });
                }
 
                Thread.Sleep(phase.DelayMs);

                onLog($"  После фазы: {pool.GetStats()}");
            }

            onLog($"\n⏳ Ожидание завершения всех задач...");
            pool.WaitForCompletion();
            onLog($"✓ Все задачи выполнены. Итого: {totalTasks} задач");
        }
    }
}
