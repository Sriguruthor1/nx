using System;
using System.Collections.Generic;
using System.Linq;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Execution Status Tracker - Real-time operation monitoring
    /// Tracks current operation, progress, and provides status updates
    /// </summary>
    public class ExecutionStatusTracker
    {
        private static ExecutionStatusTracker _instance;
        private static readonly object _lock = new object();

        private string _currentOperation;
        private OperationStatus _status;
        private DateTime _startTime;
        private DateTime _lastUpdateTime;
        private int _totalSteps;
        private int _completedSteps;
        private string _lastError;
        private readonly List<StatusUpdate> _updates;

        private ExecutionStatusTracker()
        {
            _status = OperationStatus.Idle;
            _updates = new List<StatusUpdate>();
        }

        public static ExecutionStatusTracker Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new ExecutionStatusTracker();
                        }
                    }
                }
                return _instance;
            }
        }

        public void StartOperation(string operationName, int totalSteps = 1)
        {
            lock (_lock)
            {
                _currentOperation = operationName;
                _status = OperationStatus.Running;
                _startTime = DateTime.Now;
                _lastUpdateTime = DateTime.Now;
                _totalSteps = totalSteps;
                _completedSteps = 0;
                _lastError = null;

                AddUpdate($"Started: {operationName}", UpdateType.Info);
            }
        }

        public void UpdateProgress(int completedSteps, string message = null)
        {
            lock (_lock)
            {
                _completedSteps = completedSteps;
                _lastUpdateTime = DateTime.Now;

                if (!string.IsNullOrEmpty(message))
                {
                    AddUpdate(message, UpdateType.Progress);
                }
            }
        }

        public void CompleteOperation(string message = null)
        {
            lock (_lock)
            {
                _status = OperationStatus.Completed;
                _completedSteps = _totalSteps;
                _lastUpdateTime = DateTime.Now;

                string msg = message ?? $"Completed: {_currentOperation}";
                AddUpdate(msg, UpdateType.Success);
            }
        }

        public void FailOperation(string errorMessage)
        {
            lock (_lock)
            {
                _status = OperationStatus.Failed;
                _lastError = errorMessage;
                _lastUpdateTime = DateTime.Now;

                AddUpdate($"Failed: {errorMessage}", UpdateType.Error);
            }
        }

        public void AddInfo(string message)
        {
            lock (_lock)
            {
                AddUpdate(message, UpdateType.Info);
            }
        }

        public void AddWarning(string message)
        {
            lock (_lock)
            {
                AddUpdate(message, UpdateType.Warning);
            }
        }

        private void AddUpdate(string message, UpdateType type)
        {
            var update = new StatusUpdate
            {
                Timestamp = DateTime.Now,
                Message = message,
                Type = type,
                Operation = _currentOperation
            };

            _updates.Add(update);

            // Keep only last 100 updates
            if (_updates.Count > 100)
            {
                _updates.RemoveAt(0);
            }
        }

        public StatusSnapshot GetSnapshot()
        {
            lock (_lock)
            {
                return new StatusSnapshot
                {
                    CurrentOperation = _currentOperation,
                    Status = _status,
                    StartTime = _startTime,
                    LastUpdateTime = _lastUpdateTime,
                    TotalSteps = _totalSteps,
                    CompletedSteps = _completedSteps,
                    ProgressPercentage = _totalSteps > 0 ? (_completedSteps * 100.0 / _totalSteps) : 0,
                    ElapsedTime = _status != OperationStatus.Idle ? DateTime.Now - _startTime : TimeSpan.Zero,
                    LastError = _lastError,
                    RecentUpdates = _updates.TakeLast(10).ToList()
                };
            }
        }

        public List<StatusUpdate> GetAllUpdates()
        {
            lock (_lock)
            {
                return new List<StatusUpdate>(_updates);
            }
        }

        public void Reset()
        {
            lock (_lock)
            {
                _currentOperation = null;
                _status = OperationStatus.Idle;
                _totalSteps = 0;
                _completedSteps = 0;
                _lastError = null;
                _updates.Clear();
            }
        }

        public string GetStatusText()
        {
            lock (_lock)
            {
                switch (_status)
                {
                    case OperationStatus.Idle:
                        return "Ready";

                    case OperationStatus.Running:
                        if (_totalSteps > 1)
                        {
                            return $"Running: {_currentOperation} ({_completedSteps}/{_totalSteps})";
                        }
                        return $"Running: {_currentOperation}";

                    case OperationStatus.Completed:
                        return $"Completed: {_currentOperation}";

                    case OperationStatus.Failed:
                        return $"Failed: {_lastError}";

                    default:
                        return "Unknown";
                }
            }
        }
    }

    public class StatusSnapshot
    {
        public string CurrentOperation { get; set; }
        public OperationStatus Status { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime LastUpdateTime { get; set; }
        public int TotalSteps { get; set; }
        public int CompletedSteps { get; set; }
        public double ProgressPercentage { get; set; }
        public TimeSpan ElapsedTime { get; set; }
        public string LastError { get; set; }
        public List<StatusUpdate> RecentUpdates { get; set; }

        public override string ToString()
        {
            return $"{Status}: {CurrentOperation} ({CompletedSteps}/{TotalSteps}) - {ProgressPercentage:F1}%";
        }
    }

    public class StatusUpdate
    {
        public DateTime Timestamp { get; set; }
        public string Message { get; set; }
        public UpdateType Type { get; set; }
        public string Operation { get; set; }

        public override string ToString()
        {
            string icon = Type switch
            {
                UpdateType.Success => "✓",
                UpdateType.Error => "✗",
                UpdateType.Warning => "⚠",
                UpdateType.Progress => "▶",
                _ => "•"
            };

            return $"[{Timestamp:HH:mm:ss}] {icon} {Message}";
        }
    }

    public enum OperationStatus
    {
        Idle,
        Running,
        Completed,
        Failed
    }

    public enum UpdateType
    {
        Info,
        Progress,
        Success,
        Warning,
        Error
    }
}
