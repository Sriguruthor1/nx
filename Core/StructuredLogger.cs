using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NXCadAgent.Core
{
    public static class StructuredLogger
    {
        private static readonly object _lock = new object();
        private static string _logFilePath;
        private static bool _initialized;
        private static readonly Queue<LogEntry> _logBuffer = new Queue<LogEntry>();
        private const int MaxBufferSize = 100;

        static StructuredLogger()
        {
            Initialize();
        }

        private static void Initialize()
        {
            if (_initialized) return;

            try
            {
                var logDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "NXCadAgent",
                    "Logs"
                );

                Directory.CreateDirectory(logDir);

                _logFilePath = Path.Combine(logDir, $"nxcad_{DateTime.Now:yyyyMMdd}.log");
                _initialized = true;

                Log("Logger initialized", new { LogPath = _logFilePath });
            }
            catch
            {
                _initialized = false;
            }
        }

        public static void Log(string message, object context = null)
        {
            WriteLog(LogLevel.Info, message, context, null);
        }

        public static void LogWarning(string message, object context = null)
        {
            WriteLog(LogLevel.Warning, message, context, null);
        }

        public static void LogError(string message, Exception exception, object context = null)
        {
            WriteLog(LogLevel.Error, message, context, exception);
        }

        public static void LogStep(string stepName, int stepNumber, int totalSteps, object context = null)
        {
            var stepContext = new
            {
                Step = stepNumber,
                Total = totalSteps,
                StepName = stepName,
                Context = context
            };

            WriteLog(LogLevel.Step, $"Step {stepNumber}/{totalSteps}: {stepName}", stepContext, null);
        }

        private static void WriteLog(LogLevel level, string message, object context, Exception exception)
        {
            var entry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Level = level,
                Message = message,
                Context = context,
                Exception = exception
            };

            lock (_lock)
            {
                _logBuffer.Enqueue(entry);
                
                if (_logBuffer.Count >= MaxBufferSize)
                {
                    FlushBuffer();
                }
            }

            // Also write to console for immediate feedback
            Console.WriteLine(FormatLogEntry(entry));
        }

        private static void FlushBuffer()
        {
            if (!_initialized || _logBuffer.Count == 0) return;

            try
            {
                var sb = new StringBuilder();

                while (_logBuffer.Count > 0)
                {
                    var entry = _logBuffer.Dequeue();
                    sb.AppendLine(FormatLogEntry(entry));
                }

                File.AppendAllText(_logFilePath, sb.ToString());
            }
            catch
            {
                // Silently fail to avoid disrupting operations
            }
        }

        private static string FormatLogEntry(LogEntry entry)
        {
            var sb = new StringBuilder();
            sb.Append($"[{entry.Timestamp:yyyy-MM-dd HH:mm:ss.fff}] ");
            sb.Append($"[{entry.Level}] ");
            sb.Append(entry.Message);

            if (entry.Context != null)
            {
                sb.Append(" | ");
                sb.Append(SerializeContext(entry.Context));
            }

            if (entry.Exception != null)
            {
                sb.AppendLine();
                sb.Append($"  Exception: {entry.Exception.GetType().Name}: {entry.Exception.Message}");
                if (!string.IsNullOrEmpty(entry.Exception.StackTrace))
                {
                    sb.AppendLine();
                    sb.Append($"  StackTrace: {entry.Exception.StackTrace}");
                }
            }

            return sb.ToString();
        }

        private static string SerializeContext(object context)
        {
            if (context == null) return string.Empty;

            var properties = context.GetType().GetProperties();
            var parts = new List<string>();

            foreach (var prop in properties)
            {
                try
                {
                    var value = prop.GetValue(context);
                    parts.Add($"{prop.Name}={value}");
                }
                catch
                {
                    parts.Add($"{prop.Name}=<error>");
                }
            }

            return string.Join(", ", parts);
        }

        public static void Flush()
        {
            lock (_lock)
            {
                FlushBuffer();
            }
        }

        public static string GetLogFilePath() => _logFilePath;
    }

    internal class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public LogLevel Level { get; set; }
        public string Message { get; set; }
        public object Context { get; set; }
        public Exception Exception { get; set; }
    }

    internal enum LogLevel
    {
        Info,
        Warning,
        Error,
        Step
    }
}
