using System;
using System.Collections.Generic;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// STEP 5: Action Queue System
    /// Manages queue of CAD actions for sequential execution
    /// </summary>
    public class ActionQueue
    {
        private readonly Queue<CadAction> _queue;
        private readonly List<CadAction> _executedActions;
        private readonly List<CadAction> _failedActions;
        private CadAction _currentAction;

        public ActionQueue()
        {
            _queue = new Queue<CadAction>();
            _executedActions = new List<CadAction>();
            _failedActions = new List<CadAction>();
        }

        // ============================================================
        // QUEUE MANAGEMENT
        // ============================================================

        /// <summary>
        /// Add action to queue
        /// </summary>
        public void Enqueue(CadAction action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            _queue.Enqueue(action);
            Logger.Log($"ActionQueue: Enqueued '{action.Type}' (Queue size: {_queue.Count})");
        }

        /// <summary>
        /// Add multiple actions to queue
        /// </summary>
        public void EnqueueRange(IEnumerable<CadAction> actions)
        {
            foreach (var action in actions)
            {
                Enqueue(action);
            }
        }

        /// <summary>
        /// Get next action without removing
        /// </summary>
        public CadAction Peek()
        {
            if (_queue.Count == 0)
                return null;

            return _queue.Peek();
        }

        /// <summary>
        /// Remove and return next action
        /// </summary>
        public CadAction Dequeue()
        {
            if (_queue.Count == 0)
                return null;

            CadAction action = _queue.Dequeue();
            Logger.Log($"ActionQueue: Dequeued '{action.Type}' (Remaining: {_queue.Count})");
            return action;
        }

        /// <summary>
        /// Clear all queued actions
        /// </summary>
        public void Clear()
        {
            int count = _queue.Count;
            _queue.Clear();
            Logger.Log($"ActionQueue: Cleared {count} actions");
        }

        // ============================================================
        // EXECUTION
        // ============================================================

        /// <summary>
        /// Execute all queued actions
        /// </summary>
        public ActionQueueResult ExecuteAll()
        {
            Logger.Log($"ActionQueue: Starting execution of {_queue.Count} actions");

            ActionQueueResult result = new ActionQueueResult
            {
                TotalActions = _queue.Count
            };

            while (_queue.Count > 0)
            {
                CadAction action = Dequeue();
                _currentAction = action;

                try
                {
                    Logger.Log($"ActionQueue: Executing '{action.Type}'...");
                    action.Execute();
                    
                    _executedActions.Add(action);
                    result.SuccessfulActions++;
                    
                    Logger.LogSuccess($"ActionQueue: '{action.Type}' completed");
                }
                catch (Exception ex)
                {
                    Logger.LogError($"ActionQueue: '{action.Type}' failed - {ex.Message}");
                    
                    _failedActions.Add(action);
                    result.FailedActions++;
                    result.LastError = ex.Message;

                    // Stop on error (safe rollback)
                    if (action.StopOnError)
                    {
                        Logger.LogWarning("ActionQueue: Stopping execution due to error");
                        result.StoppedOnError = true;
                        break;
                    }
                }
                finally
                {
                    _currentAction = null;
                }
            }

            result.Success = result.FailedActions == 0;
            Logger.Log($"ActionQueue: Execution complete - {result.SuccessfulActions} succeeded, {result.FailedActions} failed");

            return result;
        }

        /// <summary>
        /// Execute single action
        /// </summary>
        public bool ExecuteNext()
        {
            if (_queue.Count == 0)
            {
                Logger.LogWarning("ActionQueue: No actions to execute");
                return false;
            }

            CadAction action = Dequeue();
            _currentAction = action;

            try
            {
                Logger.Log($"ActionQueue: Executing '{action.Type}'...");
                action.Execute();
                
                _executedActions.Add(action);
                Logger.LogSuccess($"ActionQueue: '{action.Type}' completed");
                
                return true;
            }
            catch (Exception ex)
            {
                Logger.LogError($"ActionQueue: '{action.Type}' failed - {ex.Message}");
                _failedActions.Add(action);
                return false;
            }
            finally
            {
                _currentAction = null;
            }
        }

        // ============================================================
        // QUERIES
        // ============================================================

        public int Count => _queue.Count;
        public bool IsEmpty => _queue.Count == 0;
        public CadAction CurrentAction => _currentAction;
        public List<CadAction> ExecutedActions => new List<CadAction>(_executedActions);
        public List<CadAction> FailedActions => new List<CadAction>(_failedActions);

        /// <summary>
        /// Get all queued actions (without removing)
        /// </summary>
        public List<CadAction> GetQueuedActions()
        {
            return new List<CadAction>(_queue);
        }

        // ============================================================
        // HISTORY
        // ============================================================

        /// <summary>
        /// Clear execution history
        /// </summary>
        public void ClearHistory()
        {
            _executedActions.Clear();
            _failedActions.Clear();
            Logger.Log("ActionQueue: History cleared");
        }

        /// <summary>
        /// Get execution summary
        /// </summary>
        public string GetSummary()
        {
            return $"Queue: {_queue.Count}, Executed: {_executedActions.Count}, Failed: {_failedActions.Count}";
        }
    }

    // ============================================================
    // CAD ACTION
    // ============================================================

    /// <summary>
    /// Represents a single CAD action
    /// </summary>
    public class CadAction
    {
        public string Type { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
        public Action ExecuteDelegate { get; set; }
        public bool StopOnError { get; set; }
        public string Description { get; set; }

        public CadAction()
        {
            Parameters = new Dictionary<string, object>();
            StopOnError = true; // Default: stop on error for safety
        }

        /// <summary>
        /// Execute the action
        /// </summary>
        public void Execute()
        {
            if (ExecuteDelegate == null)
                throw new InvalidOperationException($"Action '{Type}' has no execute delegate");

            ExecuteDelegate.Invoke();
        }

        /// <summary>
        /// Get parameter value
        /// </summary>
        public T GetParameter<T>(string key, T defaultValue = default(T))
        {
            if (Parameters.ContainsKey(key))
            {
                try
                {
                    return (T)Parameters[key];
                }
                catch
                {
                    return defaultValue;
                }
            }
            return defaultValue;
        }

        /// <summary>
        /// Set parameter value
        /// </summary>
        public void SetParameter(string key, object value)
        {
            Parameters[key] = value;
        }

        public override string ToString()
        {
            return $"{Type}: {Description ?? "No description"}";
        }
    }

    // ============================================================
    // ACTION QUEUE RESULT
    // ============================================================

    public class ActionQueueResult
    {
        public bool Success { get; set; }
        public int TotalActions { get; set; }
        public int SuccessfulActions { get; set; }
        public int FailedActions { get; set; }
        public bool StoppedOnError { get; set; }
        public string LastError { get; set; }

        public override string ToString()
        {
            return $"Total: {TotalActions}, Success: {SuccessfulActions}, Failed: {FailedActions}, Stopped: {StoppedOnError}";
        }
    }
}
