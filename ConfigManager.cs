using System;
using System.IO;
using System.Text.Json;
using NebimToUlustransIntegrator.Properties;

namespace NebimToUlustransIntegrator
{
    public class AppConfig
    {
        public string ApiUrl { get; set; }
        public string ApiUrlExt { get; set; }
        public string ApiUsername { get; set; }
        public string ApiPassword { get; set; }
        public string SqlConnectionString { get; set; }
        public string CompanyCode { get; set; }
        public string WarehouseCodes { get; set; }
        public int LastNHours { get; set; }
        public int LastNDays { get; set; }
        public int BatchSize { get; set; } = 5000; // Default batch size for API limit (max 10000)
        public int ServiceIntervalMinutes { get; set; } = 10; // Service cycle interval in minutes
        public string NebimIntegratorUrl { get; set; } = "http://localhost:1923"; // Default
        public bool EnableIncrementalSync { get; set; } = true; // Incremental sync: only send changed data
        public bool EnableVerboseXmlLog { get; set; } = false; // Log full SOAP XML envelopes (disable for production)
        public bool EnableFlowThrough { get; set; } = false; // Send FlowThrough XML for Outbound Orders
        public string MinLogLevel { get; set; } = "Info"; // Minimum level to log (Debug, Info, Success, Warning, Error)
    }

    public static class ConfigManager
    {
        private static AppConfig _instance;

        public static AppConfig Instance
        {
            get
            {
                if (_instance == null)
                {
                    LoadConfig();
                }
                return _instance;
            }
        }

        private static string GetSecretsPath()
        {
            string secretsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "secrets.json");
            
            // Try to look two levels up if debugging in VS (bin/Debug/...)
            if (!File.Exists(secretsPath))
            {
                 string devPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..\\..\\..\\secrets.json");
                 if (File.Exists(devPath)) return devPath;
            }
            return secretsPath;
        }

        public static void LoadConfig()
        {
            string secretsPath = GetSecretsPath();

            if (File.Exists(secretsPath))
            {
                try
                {
                    string json = File.ReadAllText(secretsPath);
                    _instance = JsonSerializer.Deserialize<AppConfig>(json);
                }
                catch (Exception ex)
                {
                    // Fallback to defaults or throw
                    Logger.Log($"Error loading secrets.json: {ex.Message}", Logger.LogType.Error);
                }
            }

            if (_instance == null)
            {
                // Fallback to Settings.Settings (Legacy support if secrets.json missing)
                _instance = new AppConfig
                {
                    ApiUrl = Settings.Default.ApiUrl,
                    ApiUrlExt = Settings.Default.ApiUrlExt,
                    ApiUsername = Settings.Default.ApiUsername,
                    ApiPassword = Settings.Default.ApiPassword,
                    SqlConnectionString = Settings.Default.SqlConnectionString,
                    CompanyCode = Settings.Default.CompanyCode,
                    WarehouseCodes = Settings.Default.WarehouseCodes,
                    LastNHours = Settings.Default.LastNHours, // One assignment
                    LastNDays = Settings.Default.LastNDays,
                    NebimIntegratorUrl = "http://localhost:1923" // Default fallback
                };
            }
        }

        public static void SaveConfig()
        {
            if (_instance == null) return;

            try
            {
                string secretsPath = GetSecretsPath();
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(_instance, options);
                File.WriteAllText(secretsPath, json);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error saving secrets.json: {ex.Message}", Logger.LogType.Error);
            }
        }
    }
}
