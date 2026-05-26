using System;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Timer = System.Timers.Timer;

namespace NebimToUlustransIntegrator
{
    /// <summary>
    /// Windows Service implementation for Nebim-Ulutrans integration
    /// Runs integration cycles at specified intervals (default: 10 minutes)
    /// </summary>
    public class NebimIntegrationService
    {
        private Timer _timer;
        private IntegrationManager _manager;
        private readonly int _intervalMinutes;
        private bool _isRunning = false;
        private readonly object _lock = new object();

        public NebimIntegrationService(int intervalMinutes = 10)
        {
            _intervalMinutes = intervalMinutes;
        }

        public void Start()
        {
            try
            {
                Logger.Initialize(uiLogBox: null, isServiceMode: true);
                Logger.Log("=== Nebim Integration Windows Service Starting ===", Logger.LogType.Info);
                Logger.Log($"Service will run every {_intervalMinutes} minute(s)", Logger.LogType.Info);

                _manager = new IntegrationManager();

                // Read interval from config (secrets.json), fallback to constructor parameter
                int actualInterval = ConfigManager.Instance.ServiceIntervalMinutes > 0 
                    ? ConfigManager.Instance.ServiceIntervalMinutes : _intervalMinutes;

                // Timer setup - interval in milliseconds
                _timer = new Timer(actualInterval * 60 * 1000);
                _timer.Elapsed += OnTimerElapsed;
                _timer.AutoReset = true;
                _timer.Start();

                Logger.Log($"Service will run every {actualInterval} minute(s)", Logger.LogType.Info);

                Logger.Log("Windows Service started successfully.", Logger.LogType.Success);

                // Run first cycle immediately
                Task.Run(async () => await RunIntegrationCycle());
            }
            catch (Exception ex)
            {
                Logger.Log($"CRITICAL: Service start failed: {ex.Message}", Logger.LogType.Error);
                throw;
            }
        }

        public void Stop()
        {
            try
            {
                Logger.Log("=== Nebim Integration Windows Service Stopping ===", Logger.LogType.Info);

                _timer?.Stop();
                _timer?.Dispose();

                // Wait for current cycle to complete (max 30 seconds)
                int waitCount = 0;
                while (_isRunning && waitCount < 30)
                {
                    Thread.Sleep(1000);
                    waitCount++;
                }

                Logger.Log("Windows Service stopped successfully.", Logger.LogType.Success);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error during service stop: {ex.Message}", Logger.LogType.Error);
            }
        }

        private void OnTimerElapsed(object sender, ElapsedEventArgs e)
        {
            // Non-blocking async call
            Task.Run(async () => await RunIntegrationCycle());
        }

        private async Task RunIntegrationCycle()
        {
            // Prevent concurrent runs
            lock (_lock)
            {
                if (_isRunning)
                {
                    Logger.Log("Previous integration cycle still running, skipping this interval.", Logger.LogType.Warning);
                    return;
                }
                _isRunning = true;
            }

            try
            {
                Logger.Log($"[SERVICE] Starting scheduled integration cycle at {DateTime.Now:yyyy-MM-dd HH:mm:ss}", Logger.LogType.Info);

                var config = ConfigManager.Instance;

                // Run the full integration cycle
                await _manager.RunFullCycleAsync(
                    lastNHours: config.LastNHours,
                    lastNDays: config.LastNDays,
                    warehouseCodes: config.WarehouseCodes
                );

                Logger.Log($"[SERVICE] Integration cycle completed successfully at {DateTime.Now:yyyy-MM-dd HH:mm:ss}", Logger.LogType.Success);
            }
            catch (Exception ex)
            {
                Logger.Log($"[SERVICE] Integration cycle failed: {ex.Message}", Logger.LogType.Error);
                Logger.Log($"Stack trace: {ex.StackTrace}", Logger.LogType.Error);
            }
            finally
            {
                lock (_lock)
                {
                    _isRunning = false;
                }
            }
        }
    }
}
