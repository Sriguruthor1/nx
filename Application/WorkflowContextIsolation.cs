using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// ENTERPRISE: Workflow Context Isolation
    /// Separate context per workflow ID to prevent cross-workflow pollution
    /// Each workflow has its own isolated context that doesn't interfere with others
    /// </summary>
    public class WorkflowContextIsolation
    {
        private static WorkflowContextIsolation _instance;
        private static readonly object _lock = new object();

        private Dictionary<string, WorkflowContext> _contexts;
        private string _activeWorkflowId;
        private int _workflowCounter = 0;

        private WorkflowContextIsolation()
        {
            _contexts = new Dictionary<string, WorkflowContext>();
        }

        public static WorkflowContextIsolation Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new WorkflowContextIsolation();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // WORKFLOW CONTEXT MANAGEMENT
        // ============================================================

        /// <summary>
        /// Create new isolated workflow context
        /// </summary>
        public string CreateWorkflowContext(string workflowName = null)
        {
            lock (_lock)
            {
                _workflowCounter++;
                string workflowId = $"WF_{_workflowCounter}_{DateTime.Now:yyyyMMddHHmmss}";

                WorkflowContext context = new WorkflowContext
                {
                    WorkflowId = workflowId,
                    WorkflowName = workflowName ?? $"Workflow_{_workflowCounter}",
                    CreatedTime = DateTime.Now,
                    Dimensions = new Dictionary<string, double>(),
                    Parameters = new Dictionary<string, object>(),
                    CreatedObjects = new List<Tag>(),
                    State = WorkflowContextState.Active
                };

                _contexts[workflowId] = context;
                _activeWorkflowId = workflowId;

                Logger.Log($"WorkflowIsolation: Created context '{workflowId}' for '{context.WorkflowName}'");
                return workflowId;
            }
        }

        /// <summary>
        /// Set active workflow context
        /// </summary>
        public void SetActiveWorkflow(string workflowId)
        {
            lock (_lock)
            {
                if (!_contexts.ContainsKey(workflowId))
                {
                    throw new ArgumentException($"Workflow context '{workflowId}' does not exist");
                }

                _activeWorkflowId = workflowId;
                Logger.Log($"WorkflowIsolation: Set active workflow to '{workflowId}'");
            }
        }

        /// <summary>
        /// Get active workflow context
        /// </summary>
        public WorkflowContext GetActiveContext()
        {
            lock (_lock)
            {
                if (string.IsNullOrEmpty(_activeWorkflowId) || !_contexts.ContainsKey(_activeWorkflowId))
                {
                    throw new InvalidOperationException("No active workflow context");
                }

                return _contexts[_activeWorkflowId];
            }
        }

        /// <summary>
        /// Get workflow context by ID
        /// </summary>
        public WorkflowContext GetContext(string workflowId)
        {
            lock (_lock)
            {
                if (!_contexts.ContainsKey(workflowId))
                {
                    throw new ArgumentException($"Workflow context '{workflowId}' does not exist");
                }

                return _contexts[workflowId];
            }
        }

        // ============================================================
        // CONTEXT DATA OPERATIONS
        // ============================================================

        /// <summary>
        /// Store dimension in active workflow context
        /// </summary>
        public void StoreDimension(string key, double value)
        {
            lock (_lock)
            {
                WorkflowContext context = GetActiveContext();
                context.Dimensions[key] = value;
                Logger.Log($"WorkflowIsolation: [{context.WorkflowId}] Stored dimension {key} = {value}");
            }
        }

        /// <summary>
        /// Get dimension from active workflow context
        /// </summary>
        public double GetDimension(string key, double defaultValue = 0)
        {
            lock (_lock)
            {
                WorkflowContext context = GetActiveContext();
                
                if (context.Dimensions.ContainsKey(key))
                {
                    return context.Dimensions[key];
                }

                return defaultValue;
            }
        }

        /// <summary>
        /// Store parameter in active workflow context
        /// </summary>
        public void StoreParameter(string key, object value)
        {
            lock (_lock)
            {
                WorkflowContext context = GetActiveContext();
                context.Parameters[key] = value;
                Logger.Log($"WorkflowIsolation: [{context.WorkflowId}] Stored parameter {key}");
            }
        }

        /// <summary>
        /// Get parameter from active workflow context
        /// </summary>
        public T GetParameter<T>(string key, T defaultValue = default(T))
        {
            lock (_lock)
            {
                WorkflowContext context = GetActiveContext();
                
                if (context.Parameters.ContainsKey(key))
                {
                    try
                    {
                        return (T)context.Parameters[key];
                    }
                    catch
                    {
                        return defaultValue;
                    }
                }

                return defaultValue;
            }
        }

        /// <summary>
        /// Track created object in active workflow context
        /// </summary>
        public void TrackCreatedObject(NXObject obj)
        {
            if (obj == null)
                return;

            lock (_lock)
            {
                WorkflowContext context = GetActiveContext();
                context.CreatedObjects.Add(obj.Tag);
                Logger.Log($"WorkflowIsolation: [{context.WorkflowId}] Tracked object {obj.GetType().Name}");
            }
        }

        /// <summary>
        /// Set last created feature in active workflow context
        /// </summary>
        public void SetLastFeature(Feature feature)
        {
            lock (_lock)
            {
                WorkflowContext context = GetActiveContext();
                context.LastCreatedFeature = feature?.Tag ?? Tag.Null;
                Logger.Log($"WorkflowIsolation: [{context.WorkflowId}] Set last feature");
            }
        }

        /// <summary>
        /// Get last created feature from active workflow context
        /// </summary>
        public Feature GetLastFeature()
        {
            lock (_lock)
            {
                WorkflowContext context = GetActiveContext();
                
                if (context.LastCreatedFeature != Tag.Null)
                {
                    try
                    {
                        return NXObjectManager.Get(context.LastCreatedFeature) as Feature;
                    }
                    catch
                    {
                        return null;
                    }
                }

                return null;
            }
        }

        // ============================================================
        // WORKFLOW LIFECYCLE
        // ============================================================

        /// <summary>
        /// Complete workflow context
        /// </summary>
        public void CompleteWorkflow(string workflowId)
        {
            lock (_lock)
            {
                if (_contexts.ContainsKey(workflowId))
                {
                    WorkflowContext context = _contexts[workflowId];
                    context.State = WorkflowContextState.Completed;
                    context.CompletedTime = DateTime.Now;
                    
                    Logger.Log($"WorkflowIsolation: Completed workflow '{workflowId}' (Duration: {context.Duration.TotalSeconds:F2}s)");
                }
            }
        }

        /// <summary>
        /// Fail workflow context
        /// </summary>
        public void FailWorkflow(string workflowId, string errorMessage)
        {
            lock (_lock)
            {
                if (_contexts.ContainsKey(workflowId))
                {
                    WorkflowContext context = _contexts[workflowId];
                    context.State = WorkflowContextState.Failed;
                    context.CompletedTime = DateTime.Now;
                    context.ErrorMessage = errorMessage;
                    
                    Logger.LogError($"WorkflowIsolation: Failed workflow '{workflowId}' - {errorMessage}");
                }
            }
        }

        /// <summary>
        /// Delete workflow context and cleanup
        /// </summary>
        public void DeleteWorkflowContext(string workflowId, bool deleteObjects = false)
        {
            lock (_lock)
            {
                if (_contexts.ContainsKey(workflowId))
                {
                    WorkflowContext context = _contexts[workflowId];
                    
                    // Optionally delete created objects
                    if (deleteObjects && context.CreatedObjects.Count > 0)
                    {
                        Logger.Log($"WorkflowIsolation: Deleting {context.CreatedObjects.Count} objects from workflow '{workflowId}'");
                        
                        SafeDeleteManager deleteManager = SafeDeleteManager.Instance;
                        List<NXObject> objectsToDelete = new List<NXObject>();
                        
                        foreach (Tag tag in context.CreatedObjects)
                        {
                            try
                            {
                                NXObject obj = NXObjectManager.Get(tag);
                                if (obj != null)
                                {
                                    objectsToDelete.Add(obj);
                                }
                            }
                            catch
                            {
                                // Object may not exist
                            }
                        }
                        
                        if (objectsToDelete.Count > 0)
                        {
                            deleteManager.DeleteBatch(objectsToDelete);
                        }
                    }
                    
                    // Remove context
                    _contexts.Remove(workflowId);
                    
                    // Clear active if this was active
                    if (_activeWorkflowId == workflowId)
                    {
                        _activeWorkflowId = null;
                    }
                    
                    Logger.Log($"WorkflowIsolation: Deleted workflow context '{workflowId}'");
                }
            }
        }

        // ============================================================
        // CONTEXT QUERIES
        // ============================================================

        /// <summary>
        /// Get all workflow contexts
        /// </summary>
        public List<WorkflowContext> GetAllContexts()
        {
            lock (_lock)
            {
                return new List<WorkflowContext>(_contexts.Values);
            }
        }

        /// <summary>
        /// Get active workflows
        /// </summary>
        public List<WorkflowContext> GetActiveWorkflows()
        {
            lock (_lock)
            {
                List<WorkflowContext> active = new List<WorkflowContext>();
                
                foreach (WorkflowContext context in _contexts.Values)
                {
                    if (context.State == WorkflowContextState.Active)
                    {
                        active.Add(context);
                    }
                }
                
                return active;
            }
        }

        /// <summary>
        /// Check if workflow exists
        /// </summary>
        public bool WorkflowExists(string workflowId)
        {
            lock (_lock)
            {
                return _contexts.ContainsKey(workflowId);
            }
        }

        /// <summary>
        /// Get workflow count
        /// </summary>
        public int GetWorkflowCount()
        {
            lock (_lock)
            {
                return _contexts.Count;
            }
        }

        // ============================================================
        // CLEANUP
        // ============================================================

        /// <summary>
        /// Clear completed workflows older than threshold
        /// </summary>
        public int ClearOldWorkflows(TimeSpan threshold)
        {
            lock (_lock)
            {
                List<string> toRemove = new List<string>();
                DateTime cutoff = DateTime.Now - threshold;
                
                foreach (var kvp in _contexts)
                {
                    WorkflowContext context = kvp.Value;
                    
                    if (context.State != WorkflowContextState.Active && 
                        context.CompletedTime < cutoff)
                    {
                        toRemove.Add(kvp.Key);
                    }
                }
                
                foreach (string workflowId in toRemove)
                {
                    DeleteWorkflowContext(workflowId, deleteObjects: false);
                }
                
                if (toRemove.Count > 0)
                {
                    Logger.Log($"WorkflowIsolation: Cleared {toRemove.Count} old workflows");
                }
                
                return toRemove.Count;
            }
        }

        /// <summary>
        /// Clear all workflow contexts
        /// </summary>
        public void ClearAll()
        {
            lock (_lock)
            {
                int count = _contexts.Count;
                _contexts.Clear();
                _activeWorkflowId = null;
                Logger.Log($"WorkflowIsolation: Cleared all {count} workflow contexts");
            }
        }

        // ============================================================
        // STATISTICS
        // ============================================================

        /// <summary>
        /// Get isolation statistics
        /// </summary>
        public IsolationStats GetStats()
        {
            lock (_lock)
            {
                int activeCount = 0;
                int completedCount = 0;
                int failedCount = 0;
                
                foreach (WorkflowContext context in _contexts.Values)
                {
                    switch (context.State)
                    {
                        case WorkflowContextState.Active:
                            activeCount++;
                            break;
                        case WorkflowContextState.Completed:
                            completedCount++;
                            break;
                        case WorkflowContextState.Failed:
                            failedCount++;
                            break;
                    }
                }
                
                return new IsolationStats
                {
                    TotalWorkflows = _contexts.Count,
                    ActiveWorkflows = activeCount,
                    CompletedWorkflows = completedCount,
                    FailedWorkflows = failedCount,
                    ActiveWorkflowId = _activeWorkflowId
                };
            }
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public class WorkflowContext
    {
        public string WorkflowId { get; set; }
        public string WorkflowName { get; set; }
        public DateTime CreatedTime { get; set; }
        public DateTime CompletedTime { get; set; }
        public WorkflowContextState State { get; set; }
        public string ErrorMessage { get; set; }
        
        public Dictionary<string, double> Dimensions { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
        public List<Tag> CreatedObjects { get; set; }
        public Tag LastCreatedFeature { get; set; }
        
        public TimeSpan Duration => CompletedTime == default(DateTime) ? 
            DateTime.Now - CreatedTime : 
            CompletedTime - CreatedTime;

        public override string ToString()
        {
            return $"{WorkflowId} ({WorkflowName}): {State} - {CreatedObjects.Count} objects";
        }
    }

    public enum WorkflowContextState
    {
        Active,
        Completed,
        Failed
    }

    public class IsolationStats
    {
        public int TotalWorkflows { get; set; }
        public int ActiveWorkflows { get; set; }
        public int CompletedWorkflows { get; set; }
        public int FailedWorkflows { get; set; }
        public string ActiveWorkflowId { get; set; }

        public override string ToString()
        {
            return $"Workflows: {TotalWorkflows} total ({ActiveWorkflows} active, {CompletedWorkflows} completed, {FailedWorkflows} failed)";
        }
    }
}
