using System;
using System.Collections.Generic;
using System.Linq;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Command History - Tracks all user commands and execution results
    /// Provides undo capability, replay, and audit trail
    /// </summary>
    public class CommandHistory
    {
        private static CommandHistory _instance;
        private static readonly object _lock = new object();

        private readonly List<HistoryEntry> _history;
        private readonly int _maxHistorySize;

        private CommandHistory(int maxHistorySize = 100)
        {
            _history = new List<HistoryEntry>();
            _maxHistorySize = maxHistorySize;
        }

        public static CommandHistory Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new CommandHistory();
                        }
                    }
                }
                return _instance;
            }
        }

        public void AddEntry(string userInput, string intent, bool success, string result, string errorMessage = null)
        {
            lock (_lock)
            {
                var entry = new HistoryEntry
                {
                    Id = _history.Count + 1,
                    Timestamp = DateTime.Now,
                    UserInput = userInput,
                    Intent = intent,
                    Success = success,
                    Result = result,
                    ErrorMessage = errorMessage
                };

                _history.Add(entry);

                // Maintain max size
                if (_history.Count > _maxHistorySize)
                {
                    _history.RemoveAt(0);
                }
            }
        }

        public void AddWorkflowEntry(string userInput, int totalSteps, int completedSteps, bool success, string errorMessage = null)
        {
            lock (_lock)
            {
                var entry = new HistoryEntry
                {
                    Id = _history.Count + 1,
                    Timestamp = DateTime.Now,
                    UserInput = userInput,
                    Intent = "workflow",
                    Success = success,
                    Result = $"Completed {completedSteps}/{totalSteps} steps",
                    ErrorMessage = errorMessage,
                    IsWorkflow = true,
                    TotalSteps = totalSteps,
                    CompletedSteps = completedSteps
                };

                _history.Add(entry);

                if (_history.Count > _maxHistorySize)
                {
                    _history.RemoveAt(0);
                }
            }
        }

        public List<HistoryEntry> GetAll()
        {
            lock (_lock)
            {
                return new List<HistoryEntry>(_history);
            }
        }

        public List<HistoryEntry> GetRecent(int count = 10)
        {
            lock (_lock)
            {
                return _history.TakeLast(count).ToList();
            }
        }

        public List<HistoryEntry> GetSuccessful()
        {
            lock (_lock)
            {
                return _history.Where(e => e.Success).ToList();
            }
        }

        public List<HistoryEntry> GetFailed()
        {
            lock (_lock)
            {
                return _history.Where(e => !e.Success).ToList();
            }
        }

        public HistoryEntry GetById(int id)
        {
            lock (_lock)
            {
                return _history.FirstOrDefault(e => e.Id == id);
            }
        }

        public HistoryEntry GetLast()
        {
            lock (_lock)
            {
                return _history.LastOrDefault();
            }
        }

        public int GetTotalCount()
        {
            lock (_lock)
            {
                return _history.Count;
            }
        }

        public int GetSuccessCount()
        {
            lock (_lock)
            {
                return _history.Count(e => e.Success);
            }
        }

        public int GetFailureCount()
        {
            lock (_lock)
            {
                return _history.Count(e => !e.Success);
            }
        }

        public double GetSuccessRate()
        {
            lock (_lock)
            {
                if (_history.Count == 0)
                    return 0;

                return (_history.Count(e => e.Success) * 100.0) / _history.Count;
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _history.Clear();
            }
        }

        public string GetSummary()
        {
            lock (_lock)
            {
                int total = _history.Count;
                int success = _history.Count(e => e.Success);
                int failed = total - success;
                double successRate = total > 0 ? (success * 100.0 / total) : 0;

                return $"Total: {total} | Success: {success} | Failed: {failed} | Rate: {successRate:F1}%";
            }
        }

        public List<string> GetRecentCommands(int count = 5)
        {
            lock (_lock)
            {
                return _history.TakeLast(count).Select(e => e.UserInput).ToList();
            }
        }
    }

    public class HistoryEntry
    {
        public int Id { get; set; }
        public DateTime Timestamp { get; set; }
        public string UserInput { get; set; }
        public string Intent { get; set; }
        public bool Success { get; set; }
        public string Result { get; set; }
        public string ErrorMessage { get; set; }
        public bool IsWorkflow { get; set; }
        public int TotalSteps { get; set; }
        public int CompletedSteps { get; set; }

        public string GetStatusIcon()
        {
            return Success ? "✓" : "✗";
        }

        public string GetShortSummary()
        {
            string status = Success ? "✓" : "✗";
            string input = UserInput.Length > 50 ? UserInput.Substring(0, 47) + "..." : UserInput;
            return $"[{Id}] {status} {input}";
        }

        public override string ToString()
        {
            string status = Success ? "✓ SUCCESS" : "✗ FAILED";
            string time = Timestamp.ToString("HH:mm:ss");
            
            if (IsWorkflow)
            {
                return $"[{Id}] [{time}] {status} Workflow: {UserInput} ({CompletedSteps}/{TotalSteps} steps)";
            }
            
            return $"[{Id}] [{time}] {status} {Intent}: {UserInput}";
        }

        public string GetDetailedString()
        {
            var details = new System.Text.StringBuilder();
            details.AppendLine($"ID: {Id}");
            details.AppendLine($"Time: {Timestamp:yyyy-MM-dd HH:mm:ss}");
            details.AppendLine($"Input: {UserInput}");
            details.AppendLine($"Intent: {Intent}");
            details.AppendLine($"Status: {(Success ? "SUCCESS" : "FAILED")}");
            
            if (IsWorkflow)
            {
                details.AppendLine($"Steps: {CompletedSteps}/{TotalSteps}");
            }
            
            if (!string.IsNullOrEmpty(Result))
            {
                details.AppendLine($"Result: {Result}");
            }
            
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                details.AppendLine($"Error: {ErrorMessage}");
            }
            
            return details.ToString();
        }
    }
}
