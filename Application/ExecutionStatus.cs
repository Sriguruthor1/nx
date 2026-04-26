using System;
using System.Collections.Generic;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// STEP 3: Execution Status Tracker
    /// Tracks current operation, success/failure, and history
    /// PROVIDES UI feedback and debugging information
    /// </summary>
    public class ExecutionStatus
    {
        private static ExecutionStatus _instance;
        private static readonly object _lock = new object();

        // Current operation tracking
        private string _currentOperation;
        private OperationState _currentState;
        private string _lastError;
        private DateTime _operationStartTime;

        // Command history (last 10 commands)
        private readonly Queue<CommandHistoryEntry> _commandHistory;
        private const int MAX_HISTORY_SIZE = 10;

        // Statistics
        private int _totalCommands;
        private int _successfulCommands;
        private int _failedCommands;

        private ExecutionStatus()
        {
            _commandHistory = new Queue<CommandHistoryEntry>();
            _currentState = OperationState.Idle;
        }

        public static ExecutionStatus Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new ExecutionStatus();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // OPERATION TRACKING
        // ============================================================

        /// <summary>
        /// Start tracking a new operation
        /// </summary>
        public void StartOperation(string operationName)
        {
            _currentOperation = operationName;
            _currentState = OperationState.Processing;
            _operationStartTime = DateTime.Now;
            _lastError = null;

            Logger.Log(string.Format("▶ Operation started: {0}", operationName));
        }

        /// <summary>
        /// Mark current operation as successful
        /// </summary>
        public void MarkSuccess(string message = null)
        {
            _currentState = OperationState.Success;
            _successfulCommands++;
            _totalCommands++;

            TimeSpan duration = DateTime.Now - _operationStartTime;
            
            AddToHistory(new CommandHistoryEntry
            {
                Operation = _currentOperation,
                State = OperationState.Success,
                Message = message,
                Timestamp = DateTime.Now,
                Duration = duration
            });

            Logger.LogSuccess(string.Format("✓ Operation completed: {0} ({1:F2}s)", _currentOperation, duration.TotalSeconds));
            
            _currentState = OperationState.Idle;
        }

        /// <summary>
        /// Mark current operation as failed
        /// </summary>
        public void MarkFailure(string error)
        {
            _currentState = OperationState.Failed;
            _lastError = error;
            _failedCommands++;
            _totalCommands++;

            TimeSpan duration = DateTime.Now - _operationStartTime;

            AddToHistory(new CommandHistoryEntry
            {
                Operation = _currentOperation,
                State = OperationState.Failed,
                Message = error,
                Timestamp = DateTime.Now,
                Duration = duration
            });

            Logger.LogError(string.Format("✗ Operation failed: {0} - {1}", _currentOperation, error));
            
            _currentState = OperationState.Idle;
        }

        /// <summary>
        /// Get current operation status
        /// </summary>
        public string GetCurrentStatus()
        {
            switch (_currentState)
            {
                case OperationState.Idle:
                    return "Ready";
                case OperationState.Processing:
                    return string.Format("Processing: {0}...", _currentOperation);
                case OperationState.Success:
                    return string.Format("Completed: {0}", _currentOperation);
                case OperationState.Failed:
                    return string.Format("Error: {0}", _lastError);
                default:
                    return "Unknown";
            }
        }

        // ============================================================
        // COMMAND HISTORY
        // ============================================================

        /// <summary>
        /// Add command to history (max 10 entries)
        /// </summary>
        private void AddToHistory(CommandHistoryEntry entry)
        {
            if (_commandHistory.Count >= MAX_HISTORY_SIZE)
            {
                _commandHistory.Dequeue();
            }
            _commandHistory.Enqueue(entry);
        }

        /// <summary>
        /// Get command history
        /// </summary>
        public List<CommandHistoryEntry> GetHistory()
        {
            return new List<CommandHistoryEntry>(_commandHistory);
        }

        /// <summary>
        /// Get last command
        /// </summary>
        public CommandHistoryEntry GetLastCommand()
        {
            if (_commandHistory.Count == 0)
                return null;

            CommandHistoryEntry[] array = _commandHistory.ToArray();
            return array[array.Length - 1];
        }

        /// <summary>
        /// Clear history
        /// </summary>
        public void ClearHistory()
        {
            _commandHistory.Clear();
            Logger.Log("Command history cleared");
        }

        // ============================================================
        // STATISTICS
        // ============================================================

        /// <summary>
        /// Get execution statistics
        /// </summary>
        public ExecutionStatistics GetStatistics()
        {
            return new ExecutionStatistics
            {
                TotalCommands = _totalCommands,
                SuccessfulCommands = _successfulCommands,
                FailedCommands = _failedCommands,
                SuccessRate = _totalCommands > 0 ? (_successfulCommands * 100.0 / _totalCommands) : 0
            };
        }

        /// <summary>
        /// Reset statistics
        /// </summary>
        public void ResetStatistics()
        {
            _totalCommands = 0;
            _successfulCommands = 0;
            _failedCommands = 0;
            Logger.Log("Statistics reset");
        }

        // ============================================================
        // STATE QUERIES
        // ============================================================

        public bool IsProcessing => _currentState == OperationState.Processing;
        public bool IsIdle => _currentState == OperationState.Idle;
        public string CurrentOperation => _currentOperation;
        public string LastError => _lastError;
        public OperationState CurrentState => _currentState;
    }

    // ============================================================
    // SUPPORTING CLASSES
    // ============================================================

    public enum OperationState
    {
        Idle,
        Processing,
        Success,
        Failed
    }

    public class CommandHistoryEntry
    {
        public string Operation { get; set; }
        public OperationState State { get; set; }
        public string Message { get; set; }
        public DateTime Timestamp { get; set; }
        public TimeSpan Duration { get; set; }

        public override string ToString()
        {
            string stateIcon = State == OperationState.Success ? "✓" : "✗";
            return string.Format("[{0:HH:mm:ss}] {1} {2} ({3:F2}s) - {4}", Timestamp, stateIcon, Operation, Duration.TotalSeconds, Message);
        }
    }

    public class ExecutionStatistics
    {
        public int TotalCommands { get; set; }
        public int SuccessfulCommands { get; set; }
        public int FailedCommands { get; set; }
        public double SuccessRate { get; set; }

        public override string ToString()
        {
            return string.Format("Total: {0}, Success: {1}, Failed: {2}, Success Rate: {3:F1}%", TotalCommands, SuccessfulCommands, FailedCommands, SuccessRate);
        }
    }
}
