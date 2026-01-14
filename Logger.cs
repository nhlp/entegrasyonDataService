using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;

namespace NebimToUlustransIntegrator
{
    public static class Logger
    {
        private static readonly object _lock = new object();
        private static RichTextBox? _uiLogBox;
        private static string _logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");

        public static void Initialize(RichTextBox? uiLogBox = null)
        {
            _uiLogBox = uiLogBox;
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }
        }

        public enum LogType
        {
            Info,
            Success,
            Error,

            XmlPreview,
            Warning
        }

        public static void Log(string message, LogType type = LogType.Info)
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string logLine = $"[{timestamp}] [{type}] {message}";
            string fileName = $"Log_{DateTime.Now:yyyyMMdd}.txt";
            string filePath = Path.Combine(_logDirectory, fileName);

            // 1. Write to File (Always)
            lock (_lock)
            {
                try
                {
                    File.AppendAllText(filePath, logLine + Environment.NewLine);
                }
                catch
                {
                    // If logging fails (e.g. disk full), we swallow it to not crash the app
                }
            }

            // 2. Write to UI (If attached)
            if (_uiLogBox != null && !_uiLogBox.IsDisposed)
            {
                if (_uiLogBox.InvokeRequired)
                {
                    _uiLogBox.Invoke(new Action(() => AppendToUi(logLine, type)));
                }
                else
                {
                    AppendToUi(logLine, type);
                }
            }
        }

        private static void AppendToUi(string message, LogType type)
        {
            if (_uiLogBox == null || _uiLogBox.IsDisposed) return;

            Color color = Color.Black;
            switch (type)
            {
                case LogType.Success: color = Color.Green; break;
                case LogType.Error: color = Color.Red; break;
                case LogType.XmlPreview: color = Color.Blue; break;
                case LogType.Warning: color = Color.Orange; break;
                default: color = Color.Black; break;
            }

            _uiLogBox.SelectionStart = _uiLogBox.TextLength;
            _uiLogBox.SelectionLength = 0;
            _uiLogBox.SelectionColor = color;
            _uiLogBox.AppendText(message + Environment.NewLine);
            _uiLogBox.SelectionColor = _uiLogBox.ForeColor;
            
            // Auto-scroll
            _uiLogBox.ScrollToCaret();
        }
    }
}
