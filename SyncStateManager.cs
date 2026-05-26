using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace NebimToUlustransIntegrator
{
    /// <summary>
    /// Manages last-sync timestamps per operation to enable incremental sync.
    /// Persists state to sync_state.json alongside the executable.
    /// </summary>
    public static class SyncStateManager
    {
        private static Dictionary<string, string> _state;
        private static readonly object _lock = new object();
        private static string _filePath;

        private static string GetFilePath()
        {
            if (_filePath == null)
                _filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sync_state.json");
            return _filePath;
        }

        private static void EnsureLoaded()
        {
            if (_state != null) return;
            lock (_lock)
            {
                if (_state != null) return;
                try
                {
                    string path = GetFilePath();
                    if (File.Exists(path))
                    {
                        string json = File.ReadAllText(path);
                        _state = JsonSerializer.Deserialize<Dictionary<string, string>>(json) 
                                 ?? new Dictionary<string, string>();
                    }
                    else
                    {
                        _state = new Dictionary<string, string>();
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log($"[SyncState] Error loading sync_state.json: {ex.Message}", Logger.LogType.Warning);
                    _state = new Dictionary<string, string>();
                }
            }
        }

        /// <summary>
        /// Gets the last successful sync time for a given operation.
        /// Returns DateTime.MinValue if no previous sync recorded (triggers full sync).
        /// </summary>
        public static DateTime GetLastSyncTime(string operationName)
        {
            EnsureLoaded();
            lock (_lock)
            {
                if (_state.TryGetValue(operationName, out string value))
                {
                    if (DateTime.TryParse(value, out DateTime dt))
                        return dt;
                }
            }
            return DateTime.MinValue;
        }

        /// <summary>
        /// Records the current time as the last successful sync for a given operation.
        /// </summary>
        public static void SetLastSyncTime(string operationName, DateTime? syncTime = null)
        {
            EnsureLoaded();
            lock (_lock)
            {
                _state[operationName] = (syncTime ?? DateTime.Now).ToString("o"); // ISO 8601
            }
        }

        /// <summary>
        /// Calculates the number of hours since the last sync for incremental queries.
        /// Returns the fallback value if no previous sync exists or incremental sync is disabled.
        /// </summary>
        public static int GetHoursSinceLastSync(string operationName, int fallbackHours)
        {
            if (!ConfigManager.Instance.EnableIncrementalSync)
                return fallbackHours;

            DateTime lastSync = GetLastSyncTime(operationName);

            if (lastSync == DateTime.MinValue)
            {
                Logger.Log($"[SyncState] No previous sync for '{operationName}', using fallback: {fallbackHours}h", Logger.LogType.Info);
                return fallbackHours;
            }

            double hoursSince = (DateTime.Now - lastSync).TotalHours;

            // Minimum 1 hour to avoid zero-window, max capped at fallback
            int hours = Math.Max(1, (int)Math.Ceiling(hoursSince));

            // Safety: if somehow the time diff is huge, cap it
            if (hours > fallbackHours)
                hours = fallbackHours;

            Logger.Log($"[SyncState] Incremental sync for '{operationName}': last sync {lastSync:yyyy-MM-dd HH:mm}, using {hours}h window", Logger.LogType.Info);
            return hours;
        }

        /// <summary>
        /// Calculates the number of days since the last sync for incremental queries.
        /// Returns the fallback value if no previous sync exists or incremental sync is disabled.
        /// </summary>
        public static int GetDaysSinceLastSync(string operationName, int fallbackDays)
        {
            if (!ConfigManager.Instance.EnableIncrementalSync)
                return fallbackDays;

            DateTime lastSync = GetLastSyncTime(operationName);

            if (lastSync == DateTime.MinValue)
            {
                Logger.Log($"[SyncState] No previous sync for '{operationName}', using fallback: {fallbackDays}d", Logger.LogType.Info);
                return fallbackDays;
            }

            double daysSince = (DateTime.Now - lastSync).TotalDays;

            // Minimum 1 day to avoid zero-window, max capped at fallback
            int days = Math.Max(1, (int)Math.Ceiling(daysSince));

            if (days > fallbackDays)
                days = fallbackDays;

            Logger.Log($"[SyncState] Incremental sync for '{operationName}': last sync {lastSync:yyyy-MM-dd HH:mm}, using {days}d window", Logger.LogType.Info);
            return days;
        }

        public static void Save()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(_state, options);
                File.WriteAllText(GetFilePath(), json);
            }
            catch (Exception ex)
            {
                Logger.Log($"[SyncState] Error saving sync_state.json: {ex.Message}", Logger.LogType.Warning);
            }
        }

        /// <summary>
        /// Resets all sync state (forces full sync on next cycle).
        /// </summary>
        public static void ResetAll()
        {
            lock (_lock)
            {
                _state = new Dictionary<string, string>();
                Save();
                Logger.Log("[SyncState] All sync state has been reset. Next cycle will be a full sync.", Logger.LogType.Info);
            }
        }
    }
}
