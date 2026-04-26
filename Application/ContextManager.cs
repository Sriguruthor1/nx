using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// ENHANCED Context Manager
    /// Tracks operation context for intelligent follow-up commands
    /// Enables: "create plate" → "add holes" (remembers plate)
    /// 
    /// Features:
    /// - Track last part, dimensions, operations
    /// - Follow-up command support
    /// - Context reuse with validation
    /// - Scope control
    /// - Stale data prevention
    /// </summary>
    public class ContextManager
    {
        private static ContextManager _instance;
        private static readonly object _lock = new object();

        // Context tracking
        private Part _lastCreatedPart;
        private Feature _lastCreatedFeature;
        private Sketch _lastCreatedSketch;
        private Body _lastCreatedBody;

        // Dimension memory
        private Dictionary<string, double> _lastDimensions;
        private Dictionary<string, object> _lastParameters;

        // Operation memory
        private string _lastOperationType;
        private DateTime _lastOperationTime;
        private string _lastCommand;
        private List<string> _operationHistory;

        // Scope and expiry control
        private string _currentScope;
        private DateTime _scopeStartTime;
        private TimeSpan _contextExpiry = TimeSpan.FromMinutes(30); // Default 30 min expiry
        private Part _trackedPart; // Track which part context belongs to
        
        // ENHANCED: Stale data prevention
        private Dictionary<string, DateTime> _dimensionTimestamps;
        private Dictionary<string, DateTime> _parameterTimestamps;
        private TimeSpan _dataExpiry = TimeSpan.FromMinutes(10); // Data expires after 10 min
        private bool _autoValidateContext = true;

        private ContextManager()
        {
            _lastDimensions = new Dictionary<string, double>();
            _lastParameters = new Dictionary<string, object>();
            _dimensionTimestamps = new Dictionary<string, DateTime>();
            _parameterTimestamps = new Dictionary<string, DateTime>();
            _operationHistory = new List<string>();
            _currentScope = "default";
            _scopeStartTime = DateTime.Now;
        }

        public static ContextManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new ContextManager();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // PRODUCTION FIX: SCOPE MANAGEMENT
        // ============================================================

        /// <summary>
        /// Begin new context scope (isolates context per workflow)
        /// </summary>
        public void BeginScope(string scopeName)
        {
            _currentScope = scopeName;
            _scopeStartTime = DateTime.Now;
            Logger.Log($"Context: Scope '{scopeName}' started");
        }

        /// <summary>
        /// End current scope and optionally clear context
        /// </summary>
        public void EndScope(bool clearContext = false)
        {
            Logger.Log($"Context: Scope '{_currentScope}' ended (Duration: {(DateTime.Now - _scopeStartTime).TotalSeconds:F1}s)");
            
            if (clearContext)
            {
                ClearContext();
            }
            
            _currentScope = "default";
            _scopeStartTime = DateTime.Now;
        }

        /// <summary>
        /// Get current scope name
        /// </summary>
        public string CurrentScope => _currentScope;

        /// <summary>
        /// Set context expiry time
        /// </summary>
        public void SetContextExpiry(TimeSpan expiry)
        {
            _contextExpiry = expiry;
            Logger.Log($"Context: Expiry set to {expiry.TotalMinutes:F1} minutes");
        }

        /// <summary>
        /// Set data expiry time (for dimensions/parameters)
        /// </summary>
        public void SetDataExpiry(TimeSpan expiry)
        {
            _dataExpiry = expiry;
            Logger.Log($"Context: Data expiry set to {expiry.TotalMinutes:F1} minutes");
        }

        /// <summary>
        /// Enable/disable automatic context validation
        /// </summary>
        public void SetAutoValidation(bool enabled)
        {
            _autoValidateContext = enabled;
            Logger.Log($"Context: Auto-validation {(enabled ? "enabled" : "disabled")}");
        }

        /// <summary>
        /// Check if context has expired
        /// </summary>
        public bool IsContextExpired()
        {
            if (_lastOperationTime == default(DateTime))
                return false;

            return (DateTime.Now - _lastOperationTime) > _contextExpiry;
        }

        /// <summary>
        /// PRODUCTION FIX: Reset context when work part changes
        /// </summary>
        public void ResetOnNewPart(Part newPart)
        {
            if (_trackedPart != null && _trackedPart != newPart)
            {
                Logger.LogWarning($"Context: Work part changed from '{_trackedPart.Name}' to '{newPart.Name}' - resetting context");
                ClearContext();
            }
            
            _trackedPart = newPart;
        }

        /// <summary>
        /// Get tracked part
        /// </summary>
        public Part TrackedPart => _trackedPart;

        // ============================================================
        // PART CONTEXT
        // ============================================================

        public Part LastCreatedPart
        {
            get => _lastCreatedPart;
            set
            {
                _lastCreatedPart = value;
                _trackedPart = value; // PRODUCTION FIX: Track part changes
                Logger.Log($"Context: Last created part = {value?.Name ?? "null"}");
            }
        }

        public Feature LastCreatedFeature
        {
            get => _lastCreatedFeature;
            set
            {
                _lastCreatedFeature = value;
                Logger.Log($"Context: Last created feature = {value?.Name ?? "null"}");
            }
        }

        public Sketch LastCreatedSketch
        {
            get => _lastCreatedSketch;
            set
            {
                _lastCreatedSketch = value;
                Logger.Log($"Context: Last created sketch = {value?.Name ?? "null"}");
            }
        }

        public Body LastCreatedBody
        {
            get => _lastCreatedBody;
            set
            {
                _lastCreatedBody = value;
                Logger.Log($"Context: Last created body = {value?.Name ?? "null"}");
            }
        }

        // ============================================================
        // DIMENSION MEMORY
        // ============================================================

        /// <summary>
        /// Store dimension for later recall with timestamp
        /// </summary>
        public void StoreDimension(string key, double value)
        {
            if (IsContextExpired())
            {
                Logger.LogWarning("Context: Context expired, clearing before storing new dimension");
                ClearDimensions();
            }
            
            _lastDimensions[key] = value;
            _dimensionTimestamps[key] = DateTime.Now;
            Logger.Log($"Context: Stored dimension {key} = {value}");
        }

        /// <summary>
        /// Get stored dimension with expiry check
        /// </summary>
        public double GetDimension(string key, double defaultValue = 0)
        {
            if (IsContextExpired())
            {
                Logger.LogWarning("Context: Context expired, returning default value");
                return defaultValue;
            }
            
            if (_lastDimensions.ContainsKey(key))
            {
                // Check if data is stale
                if (IsDimensionStale(key))
                {
                    Logger.LogWarning($"Context: Dimension {key} is stale (>{_dataExpiry.TotalMinutes:F1} min old), returning default");
                    return defaultValue;
                }
                
                double value = _lastDimensions[key];
                Logger.Log($"Context: Retrieved dimension {key} = {value}");
                return value;
            }

            Logger.Log($"Context: Dimension {key} not found, using default = {defaultValue}");
            return defaultValue;
        }

        /// <summary>
        /// Check if dimension data is stale
        /// </summary>
        private bool IsDimensionStale(string key)
        {
            if (!_dimensionTimestamps.ContainsKey(key))
                return true;
            
            TimeSpan age = DateTime.Now - _dimensionTimestamps[key];
            return age > _dataExpiry;
        }

        /// <summary>
        /// Check if dimension exists
        /// </summary>
        public bool HasDimension(string key)
        {
            return _lastDimensions.ContainsKey(key);
        }

        /// <summary>
        /// Store multiple dimensions at once
        /// </summary>
        public void StoreDimensions(Dictionary<string, double> dimensions)
        {
            foreach (var kvp in dimensions)
            {
                StoreDimension(kvp.Key, kvp.Value);
            }
        }

        /// <summary>
        /// Get all stored dimensions
        /// </summary>
        public Dictionary<string, double> GetAllDimensions()
        {
            return new Dictionary<string, double>(_lastDimensions);
        }

        // ============================================================
        // PARAMETER MEMORY
        // ============================================================

        /// <summary>
        /// Store generic parameter with timestamp
        /// </summary>
        public void StoreParameter(string key, object value)
        {
            _lastParameters[key] = value;
            _parameterTimestamps[key] = DateTime.Now;
            Logger.Log($"Context: Stored parameter {key} = {value}");
        }

        /// <summary>
        /// Get stored parameter with expiry check
        /// </summary>
        public T GetParameter<T>(string key, T defaultValue = default(T))
        {
            if (_lastParameters.ContainsKey(key))
            {
                // Check if data is stale
                if (IsParameterStale(key))
                {
                    Logger.LogWarning($"Context: Parameter {key} is stale, returning default");
                    return defaultValue;
                }
                
                try
                {
                    T value = (T)_lastParameters[key];
                    Logger.Log($"Context: Retrieved parameter {key} = {value}");
                    return value;
                }
                catch
                {
                    Logger.LogWarning($"Context: Failed to cast parameter {key}");
                }
            }

            Logger.Log($"Context: Parameter {key} not found, using default = {defaultValue}");
            return defaultValue;
        }

        /// <summary>
        /// Check if parameter data is stale
        /// </summary>
        private bool IsParameterStale(string key)
        {
            if (!_parameterTimestamps.ContainsKey(key))
                return true;
            
            TimeSpan age = DateTime.Now - _parameterTimestamps[key];
            return age > _dataExpiry;
        }

        /// <summary>
        /// Check if parameter exists
        /// </summary>
        public bool HasParameter(string key)
        {
            return _lastParameters.ContainsKey(key);
        }

        // ============================================================
        // OPERATION MEMORY
        // ============================================================

        /// <summary>
        /// Record operation for context with history
        /// </summary>
        public void RecordOperation(string operationType, string command)
        {
            _lastOperationType = operationType;
            _lastCommand = command;
            _lastOperationTime = DateTime.Now;
            
            // Add to history (keep last 20)
            string historyEntry = $"[{DateTime.Now:HH:mm:ss}] {operationType}: {command}";
            _operationHistory.Add(historyEntry);
            if (_operationHistory.Count > 20)
            {
                _operationHistory.RemoveAt(0);
            }

            Logger.Log($"Context: Recorded operation '{operationType}' from command '{command}'");
        }

        /// <summary>
        /// Get operation history
        /// </summary>
        public List<string> GetOperationHistory()
        {
            return new List<string>(_operationHistory);
        }

        /// <summary>
        /// Get last N operations
        /// </summary>
        public List<string> GetRecentOperations(int count)
        {
            int start = Math.Max(0, _operationHistory.Count - count);
            int length = Math.Min(count, _operationHistory.Count);
            return _operationHistory.GetRange(start, length);
        }

        public string LastOperationType => _lastOperationType;
        public string LastCommand => _lastCommand;
        public DateTime LastOperationTime => _lastOperationTime;

        /// <summary>
        /// Get time since last operation
        /// </summary>
        public TimeSpan TimeSinceLastOperation()
        {
            if (_lastOperationTime == default(DateTime))
                return TimeSpan.MaxValue;

            return DateTime.Now - _lastOperationTime;
        }

        // ============================================================
        // SMART INFERENCE
        // ============================================================

        /// <summary>
        /// Infer missing dimensions from context
        /// Example: "add holes" → use last plate dimensions
        /// </summary>
        public Dictionary<string, double> InferDimensions(string operationType)
        {
            Dictionary<string, double> inferred = new Dictionary<string, double>();

            switch (operationType.ToLower())
            {
                case "hole":
                case "holes":
                    // Use last hole diameter or default
                    inferred["Diameter"] = GetDimension("HoleDiameter", 10);
                    inferred["Depth"] = GetDimension("HoleDepth", 10);
                    break;

                case "fillet":
                    // Use last fillet radius or default
                    inferred["Radius"] = GetDimension("FilletRadius", 2);
                    break;

                case "chamfer":
                    // Use last chamfer distance or default
                    inferred["Distance"] = GetDimension("ChamferDistance", 1.5);
                    break;

                case "plate":
                    // Use last plate dimensions or defaults
                    inferred["Length"] = GetDimension("PlateLength", 100);
                    inferred["Width"] = GetDimension("PlateWidth", 50);
                    inferred["Height"] = GetDimension("PlateHeight", 10);
                    break;

                case "cylinder":
                    // Use last cylinder dimensions or defaults
                    inferred["Diameter"] = GetDimension("CylinderDiameter", 20);
                    inferred["Height"] = GetDimension("CylinderHeight", 100);
                    break;
            }

            if (inferred.Count > 0)
            {
                Logger.Log($"Context: Inferred {inferred.Count} dimensions for '{operationType}'");
            }

            return inferred;
        }

        /// <summary>
        /// Check if we can perform follow-up operation
        /// </summary>
        public bool CanPerformFollowUp(string operationType)
        {
            // Check if context is expired
            if (IsContextExpired())
            {
                Logger.LogWarning($"Context: Cannot perform follow-up '{operationType}' - context expired");
                return false;
            }
            
            switch (operationType.ToLower())
            {
                case "hole":
                case "holes":
                case "fillet":
                case "chamfer":
                case "pattern":
                    // These require existing body
                    bool hasBody = _lastCreatedBody != null || _lastCreatedFeature != null;
                    if (!hasBody)
                    {
                        Logger.LogWarning($"Context: Cannot perform '{operationType}' - no existing body/feature");
                    }
                    return hasBody;

                case "extrude":
                    // Requires sketch
                    bool hasSketch = _lastCreatedSketch != null;
                    if (!hasSketch)
                    {
                        Logger.LogWarning($"Context: Cannot perform extrude - no existing sketch");
                    }
                    return hasSketch;

                default:
                    return true;
            }
        }

        /// <summary>
        /// Validate context for operation
        /// </summary>
        public ContextValidationResult ValidateContext(string operationType)
        {
            ContextValidationResult result = new ContextValidationResult
            {
                IsValid = true,
                OperationType = operationType
            };

            // Check expiry
            if (IsContextExpired())
            {
                result.IsValid = false;
                result.Warnings.Add("Context has expired");
            }

            // Check part tracking
            if (_autoValidateContext && _trackedPart != null)
            {
                try
                {
                    Session session = NXSession.Instance.GetSession();
                    if (session.Parts.Work != _trackedPart)
                    {
                        result.IsValid = false;
                        result.Warnings.Add("Work part has changed");
                    }
                }
                catch (Exception ex)
                {
                    result.Warnings.Add($"Could not validate work part: {ex.Message}");
                }
            }

            // Check operation-specific requirements
            if (!CanPerformFollowUp(operationType))
            {
                result.IsValid = false;
                result.Warnings.Add($"Missing required context for '{operationType}'");
            }

            // Check for stale dimensions
            int staleDimensions = 0;
            foreach (string key in _lastDimensions.Keys)
            {
                if (IsDimensionStale(key))
                {
                    staleDimensions++;
                }
            }
            if (staleDimensions > 0)
            {
                result.Warnings.Add($"{staleDimensions} dimension(s) are stale");
            }

            return result;
        }

        // ============================================================
        // CONTEXT RESET
        // ============================================================

        /// <summary>
        /// Clear all context (for new session)
        /// </summary>
        public void ClearContext()
        {
            _lastCreatedPart = null;
            _lastCreatedFeature = null;
            _lastCreatedSketch = null;
            _lastCreatedBody = null;
            _lastDimensions.Clear();
            _lastParameters.Clear();
            _dimensionTimestamps.Clear();
            _parameterTimestamps.Clear();
            _operationHistory.Clear();
            _lastOperationType = null;
            _lastCommand = null;
            _lastOperationTime = default(DateTime);
            _currentScope = "default";
            _scopeStartTime = DateTime.Now;
            // Note: Don't clear _trackedPart - it tracks current work part

            Logger.Log("Context: All context cleared");
        }

        /// <summary>
        /// Clear only dimensions (keep objects)
        /// </summary>
        public void ClearDimensions()
        {
            _lastDimensions.Clear();
            _dimensionTimestamps.Clear();
            Logger.Log("Context: Dimensions cleared");
        }

        /// <summary>
        /// Clear only parameters (keep objects)
        /// </summary>
        public void ClearParameters()
        {
            _lastParameters.Clear();
            _parameterTimestamps.Clear();
            Logger.Log("Context: Parameters cleared");
        }

        /// <summary>
        /// Clear stale data only
        /// </summary>
        public void ClearStaleData()
        {
            int clearedDimensions = 0;
            int clearedParameters = 0;

            // Clear stale dimensions
            List<string> staleDimKeys = new List<string>();
            foreach (string key in _lastDimensions.Keys)
            {
                if (IsDimensionStale(key))
                {
                    staleDimKeys.Add(key);
                }
            }
            foreach (string key in staleDimKeys)
            {
                _lastDimensions.Remove(key);
                _dimensionTimestamps.Remove(key);
                clearedDimensions++;
            }

            // Clear stale parameters
            List<string> staleParamKeys = new List<string>();
            foreach (string key in _lastParameters.Keys)
            {
                if (IsParameterStale(key))
                {
                    staleParamKeys.Add(key);
                }
            }
            foreach (string key in staleParamKeys)
            {
                _lastParameters.Remove(key);
                _parameterTimestamps.Remove(key);
                clearedParameters++;
            }

            if (clearedDimensions > 0 || clearedParameters > 0)
            {
                Logger.Log($"Context: Cleared {clearedDimensions} stale dimension(s) and {clearedParameters} stale parameter(s)");
            }
        }

        // ============================================================
        // CONTEXT SUMMARY
        // ============================================================

        /// <summary>
        /// Get context summary for debugging
        /// </summary>
        public string GetContextSummary()
        {
            List<string> summary = new List<string>();

            summary.Add("=== CONTEXT SUMMARY ===");
            summary.Add($"Scope: {_currentScope}");
            summary.Add($"Tracked Part: {_trackedPart?.Name ?? "none"}");
            summary.Add($"Last Part: {_lastCreatedPart?.Name ?? "none"}");
            summary.Add($"Last Feature: {_lastCreatedFeature?.Name ?? "none"}");
            summary.Add($"Last Sketch: {_lastCreatedSketch?.Name ?? "none"}");
            summary.Add($"Last Body: {_lastCreatedBody?.Name ?? "none"}");
            summary.Add($"Last Operation: {_lastOperationType ?? "none"}");
            summary.Add($"Last Command: {_lastCommand ?? "none"}");
            summary.Add($"Time Since Last Op: {TimeSinceLastOperation().TotalSeconds:F1}s");
            summary.Add($"Context Expired: {IsContextExpired()}");
            summary.Add($"Stored Dimensions: {_lastDimensions.Count}");
            summary.Add($"Stored Parameters: {_lastParameters.Count}");
            summary.Add($"Operation History: {_operationHistory.Count} entries");

            if (_lastDimensions.Count > 0)
            {
                summary.Add("Dimensions:");
                foreach (var kvp in _lastDimensions)
                {
                    bool isStale = IsDimensionStale(kvp.Key);
                    string staleMarker = isStale ? " [STALE]" : "";
                    TimeSpan age = DateTime.Now - _dimensionTimestamps[kvp.Key];
                    summary.Add($"  {kvp.Key} = {kvp.Value} (age: {age.TotalMinutes:F1}m){staleMarker}");
                }
            }

            if (_operationHistory.Count > 0)
            {
                summary.Add("Recent Operations:");
                foreach (string entry in GetRecentOperations(5))
                {
                    summary.Add($"  {entry}");
                }
            }

            summary.Add("======================");

            return string.Join("\n", summary);
        }
    }

    // ============================================================
    // CONTEXT VALIDATION RESULT
    // ============================================================

    /// <summary>
    /// Result of context validation
    /// </summary>
    public class ContextValidationResult
    {
        public bool IsValid { get; set; }
        public string OperationType { get; set; }
        public List<string> Warnings { get; set; }

        public ContextValidationResult()
        {
            Warnings = new List<string>();
        }

        public override string ToString()
        {
            if (IsValid)
            {
                return $"Context valid for '{OperationType}'";
            }
            else
            {
                return $"Context invalid for '{OperationType}': {string.Join(", ", Warnings)}";
            }
        }
    }
}
