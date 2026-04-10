using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace TestLibrary
{
    public class CustomThreadPool : IDisposable
    {
        private readonly Queue<Action> _taskQueue = new Queue<Action>();
        private readonly List<WorkerInfo> _workers = new List<WorkerInfo>();
        private readonly object _lock = new object();
        
        private readonly int _minThreads, _maxThreads, _idleTimeout, _queueThreshold, _hangTimeout;
        private int _activeThreads = 0;
        private bool _isShuttingDown = false;
        private Timer _watchdogTimer;

        private class WorkerInfo
        {
            public Thread Thread { get; set; }
            public bool IsCore { get; set; }
            public DateTime LastActivityTime { get; set; }
            public bool IsActive { get; set; }
        }

        public int ActiveThreads => _activeThreads;
        public int QueuedTasks { get { lock (_lock) return _taskQueue.Count; } }
        public int TotalThreads { get { lock (_lock) return _workers.Count; } }

        public event Action<string> OnLog;
        public event Action<int> OnThreadCreated;
        public event Action<int> OnThreadTerminated;
        public event Action<int> OnTaskQueued;
        public event Action<int> OnTaskStarted;
        public event Action<int> OnTaskCompleted;
        public event Action<string> OnThreadHung;
        public event Action OnPoolShutdown;

        public CustomThreadPool(int minThreads = 2, int maxThreads = 8, 
                                int idleTimeout = 5000, int queueThreshold = 3,
                                int hangTimeout = 30000)
        {
            _minThreads = minThreads;
            _maxThreads = maxThreads;
            _idleTimeout = idleTimeout;
            _queueThreshold = queueThreshold;
            _hangTimeout = hangTimeout;

            Log($"ThreadPool создан: Min={minThreads}, Max={maxThreads}, HangTimeout={hangTimeout}ms");

            for (int i = 0; i < _minThreads; i++)
            {
                CreateThread(isCore: true);
            }

            _watchdogTimer = new Timer(CheckForHungThreads, null, _hangTimeout, _hangTimeout);
        }

        private void CheckForHungThreads(object state)
        {
            if (_isShuttingDown) return;

            lock (_lock)
            {
                var now = DateTime.Now;
                var hungWorkers = _workers
                    .Where(w => w.IsActive && (now - w.LastActivityTime).TotalMilliseconds > _hangTimeout)
                    .ToList();

                foreach (var hung in hungWorkers)
                {
                    Log($"⚠ ОБНАРУЖЕН ЗАВИСШИЙ ПОТОК: {hung.Thread.Name}");
                    OnThreadHung?.Invoke(hung.Thread.Name);
                    
                    hung.IsActive = false;
                    try { hung.Thread.Interrupt(); } catch { }

                    if (_workers.Count < _maxThreads)
                    {
                        CreateThread(isCore: hung.IsCore);
                        Log($"✓ Создан поток на замену зависшего");
                    }
                }
            }
        }

        public void QueueTask(Action task)
        {
            lock (_lock)
            {
                _taskQueue.Enqueue(task);
                Log($"Задача добавлена в очередь. Размер очереди: {_taskQueue.Count}");
                OnTaskQueued?.Invoke(_taskQueue.Count);

                if (_taskQueue.Count > _queueThreshold && _workers.Count < _maxThreads)
                {
                    CreateThread(isCore: false);
                }

                Monitor.Pulse(_lock);
            }
        }

        private void CreateThread(bool isCore)
        {
            var worker = new WorkerInfo
            {
                Thread = new Thread(WorkerThread)
                {
                    IsBackground = true,
                    Name = $"Worker-{_workers.Count + 1}{(isCore ? "-CORE" : "")}"
                },
                IsCore = isCore,
                LastActivityTime = DateTime.Now,
                IsActive = true
            };

            _workers.Add(worker);
            worker.Thread.Start(worker);
            
            Log($"Создан поток: {worker.Thread.Name}. Всего потоков: {_workers.Count}");
            OnThreadCreated?.Invoke(_workers.Count);
        }

        private void WorkerThread(object state)
        {
            var workerInfo = (WorkerInfo)state;
            string threadName = Thread.CurrentThread.Name;

            Log($"{threadName} запущен");

            while (!_isShuttingDown)
            {
                Action task = null;

                lock (_lock)
                {
                    if (!workerInfo.IsActive)
                    {
                        _workers.Remove(workerInfo);
                        Log($"{threadName} завершен (помечен как зависший)");
                        OnThreadTerminated?.Invoke(_workers.Count);
                        return;
                    }

                    while (_taskQueue.Count == 0 && !_isShuttingDown)
                    {
                        bool signaled = Monitor.Wait(_lock, _idleTimeout);

                        if (!signaled && !workerInfo.IsCore && _taskQueue.Count == 0)
                        {
                            _workers.Remove(workerInfo);
                            Log($"{threadName} завершается (idle timeout). Осталось: {_workers.Count}");
                            OnThreadTerminated?.Invoke(_workers.Count);
                            return;
                        }
                    }

                    if (_isShuttingDown)
                        break;

                    if (_taskQueue.Count > 0)
                    {
                        task = _taskQueue.Dequeue();
                        Interlocked.Increment(ref _activeThreads);
                        workerInfo.LastActivityTime = DateTime.Now;
                        Log($"{threadName} взял задачу. Осталось в очереди: {_taskQueue.Count}");
                        OnTaskStarted?.Invoke(_activeThreads);
                    }
                }

                if (task != null)
                {
                    try
                    {
                        task();
                        
                        lock (_lock)
                        {
                            workerInfo.LastActivityTime = DateTime.Now;
                        }
                    }
                    catch (ThreadInterruptedException)
                    {
                        Log($"{threadName} прерван (зависший поток)");
                        return;
                    }
                    catch (Exception ex)
                    {
                        Log($"ОШИБКА в {threadName}: {ex.Message}");
                        
                        if (workerInfo.IsCore)
                        {
                            lock (_lock)
                            {
                                if (_workers.Count < _maxThreads)
                                {
                                    CreateThread(isCore: true);
                                    Log($"Восстановлен core поток после ошибки");
                                }
                            }
                        }
                    }
                    finally
                    {
                        Interlocked.Decrement(ref _activeThreads);
                        OnTaskCompleted?.Invoke(_activeThreads);
                    }
                }
            }

            Log($"{threadName} завершен");
        }

        public void WaitForCompletion()
        {
            while (true)
            {
                lock (_lock)
                {
                    if (_taskQueue.Count == 0 && _activeThreads == 0)
                        break;
                }
                Thread.Sleep(100);
            }
        }

        public void Dispose()
        {
            Log("Начинается завершение ThreadPool...");
            OnPoolShutdown?.Invoke();
            
            _watchdogTimer?.Dispose();
            
            lock (_lock)
            {
                _isShuttingDown = true;
                Monitor.PulseAll(_lock);
            }

            foreach (var worker in _workers.ToArray())
            {
                if (worker.Thread.IsAlive)
                    worker.Thread.Join(5000);
            }

            Log($"ThreadPool завершен");
        }

        private void Log(string message)
        {
            OnLog?.Invoke($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
        }

        public string GetStats()
        {
            return $"Потоки: {_workers.Count} (активных: {_activeThreads}), Очередь: {QueuedTasks}";
        }
    }
}
