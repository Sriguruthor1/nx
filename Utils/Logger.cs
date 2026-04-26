using System;
using System.IO;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Simple file logger for all NX operations
    /// </summary>
    public static class Logger
    {
        private static string _logPath = "";

        public static void Init(string logDirectory)
        {
            if (!Directory.Exists(logDirectory))
                Directory.CreateDirectory(logDirectory);

            string fileName = "NXAgent_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".log";
            _logPath = Path.Combine(logDirectory, fileName);
            Log("=== NX CAD Agent Session Started ===");
        }

        public static void Log(string message)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] INFO  : " + message;
            Console.WriteLine(line);
            WriteToFile(line);
        }

        public static void LogError(string message)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] ERROR : " + message;
            Console.WriteLine(line);
            WriteToFile(line);
        }

        public static void LogSuccess(string message)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] OK    : " + message;
            Console.WriteLine(line);
            WriteToFile(line);
        }

        public static void LogWarning(string message)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] WARN  : " + message;
            Console.WriteLine(line);
            WriteToFile(line);
        }

        private static void WriteToFile(string line)
        {
            try
            {
                if (!string.IsNullOrEmpty(_logPath))
                    File.AppendAllText(_logPath, line + Environment.NewLine);
            }
            catch { /* silent fail if log file not writable */ }
        }
    }
}
