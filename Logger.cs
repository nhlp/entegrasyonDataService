using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Concurrent;
using System.Threading;
using System.Linq;

namespace NebimToUlustransIntegrator
{
    public static class Logger
    {
        public enum LogType
        {
            Debug,
            Info,
            Success,
            Warning,
            Error,
            XmlPreview
        }

        private class LogEntry
        {
            public string Message { get; set; }
            public LogType Type { get; set; }
            public DateTime Timestamp { get; set; }
        }

        private static readonly object _lock = new object();
        private static RichTextBox? _uiLogBox;
        private static string _logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
        private static string _logFilePrefix = "integration";
        
        private static readonly BlockingCollection<LogEntry> _logQueue = new BlockingCollection<LogEntry>();
        private static readonly Thread _logThread;
        private static LogType _fileMinLevel = LogType.Info;
        private static LogType _uiMinLevel = LogType.Debug; // Arabaüz her zaman detaylı

        static Logger()
        {
            _logThread = new Thread(ProcessLogs) { IsBackground = true, Name = "BackgroundLogger" };
            _logThread.Start();
        }

        public static void Initialize(RichTextBox? uiLogBox = null, bool isServiceMode = false)
        {
            _uiLogBox = uiLogBox;
            _logFilePrefix = isServiceMode ? "integration_service" : "integration";
            
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }

            if (ConfigManager.Instance != null && Enum.TryParse(ConfigManager.Instance.MinLogLevel, out LogType level))
            {
                _fileMinLevel = level;
            }
        }

        public static void Log(string message, LogType type = LogType.Info)
        {
            _logQueue.Add(new LogEntry { Message = message, Type = type, Timestamp = DateTime.Now });
        }

        private static void ProcessLogs()
        {
            foreach (var entry in _logQueue.GetConsumingEnumerable())
            {
                try
                {
                    string timestamp = entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
                    string logLine = $"[{timestamp}] [{entry.Type}] {entry.Message}";
                    
                    string fileName = $"{_logFilePrefix}_{entry.Timestamp:yyyyMMdd}.log";
                    string filePath = Path.Combine(_logDirectory, fileName);

                    // 1. Write to File (If matches file level)
                    if (entry.Type == LogType.XmlPreview || entry.Type >= _fileMinLevel)
                    {
                        lock (_lock)
                        {
                            File.AppendAllText(filePath, logLine + Environment.NewLine);
                        }
                    }

                    // 2. Write to UI (If matches UI level)
                    if (_uiLogBox != null && !_uiLogBox.IsDisposed && _uiLogBox.IsHandleCreated && (entry.Type == LogType.XmlPreview || entry.Type >= _uiMinLevel))
                    {
                        try
                        {
                            _uiLogBox.BeginInvoke(new Action(() => AppendToRichTextBox(logLine, entry.Type)));
                        }
                        catch { }
                    }
                }
                catch { }
            }
        }

        private static void AppendToRichTextBox(string logLine, LogType type)
        {
            if (_uiLogBox == null || _uiLogBox.IsDisposed) return;

            try
            {
                lock (_lock)
                {
                    _uiLogBox.SelectionStart = _uiLogBox.TextLength;
                    _uiLogBox.SelectionLength = 0;
                    _uiLogBox.SelectionColor = GetColorForType(type);
                    _uiLogBox.AppendText(logLine + Environment.NewLine);
                    _uiLogBox.SelectionColor = _uiLogBox.ForeColor;
                    _uiLogBox.ScrollToCaret();
                }
            }
            catch { }
        }

        private static Color GetColorForType(LogType type)
        {
            return type switch
            {
                LogType.Success => Color.Green,
                LogType.Error => Color.Red,
                LogType.Warning => Color.Orange,
                LogType.XmlPreview => Color.Blue,
                _ => Color.Black
            };
        }
    }
}
