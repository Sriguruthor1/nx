using System;
using System.Threading;
using NXOpen;
using NXCadAgent.Core;

namespace NXCadAgent.Infrastructure
{
    /// <summary>
    /// ENTERPRISE: NX Thread Safety Manager
    /// Wraps all NX calls in locks to prevent concurrent execution
    /// NXOpen API is NOT thread-safe - must serialize all access
    /// </summary>
    public class NXThreadSafetyManager
    {
        private static NXThreadSafetyManager _instance;
        private static readonly object _instanceLock = new object();
        
        // CRITICAL: Single lock for ALL NX operations
        private readonly object _nxLock = new object();
        
        // Thread tracking
        private int _currentThreadId = -1;
        private int _lockCount = 0;
        private DateTime _lockAcquiredTime;
        
        // Statistics
        private int _totalLockAcquisitions = 0;
        private int _totalWaitTime = 0;
        private int _maxWaitTime = 0;

        private NXThreadSafetyManager()
        {
        }

        public static NXThreadSafetyManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_instanceLock)
                    {
                        if (_instance == null)
                        {
                            _instance = new NXThreadSafetyManager();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // THREAD-SAFE EXECUTION
        // ============================================================

        /// <summary>
        /// Execute NX operation with thread safety
        /// CRITICAL: All NX API calls MUST go through this method
        /// </summary>
        public T ExecuteNXOperation<T>(string operationName, Func<T> operation)
        {
            int threadId = Thread.CurrentThread.ManagedThreadId;
            DateTime startWait = DateTime.Now;
            
            try
            {
                // Acquire lock
                Monitor.Enter(_nxLock);
                
                TimeSpan waitTime = DateTime.Now - startWait;
                int waitMs = (int)waitTime.TotalMilliseconds;
                
                // Update statistics
                _totalLockAcquisitions++;
                _totalWaitTime += waitMs;
                if (waitMs > _maxWaitTime)
                    _maxWaitTime = waitMs;
                
                // Track current thread
                _currentThreadId = threadId;
                _lockCount++;
                _lockAcquiredTime = DateTime.Now;
                
                if (waitMs > 100)
                {
                    Logger.LogWarning($"NXThreadSafety: Thread {threadId} waited {waitMs}ms for lock on '{operationName}'");
                }
                else
                {
                    Logger.Log($"NXThreadSafety: Thread {threadId} acquired lock for '{operationName}' (waited {waitMs}ms)");
                }
                
                // Execute operation
                T result = operation();
                
                TimeSpan executionTime = DateTime.Now - _lockAcquiredTime;
                Logger.Log($"NXThreadSafety: '{operationName}' completed in {executionTime.TotalMilliseconds:F2}ms");
                
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError($"NXThreadSafety: '{operationName}' failed - {ex.Message}");
                throw;
            }
            finally
            {
                // Release lock
                _lockCount--;
                _currentThreadId = -1;
                Monitor.Exit(_nxLock);
                
                Logger.Log($"NXThreadSafety: Thread {threadId} released lock for '{operationName}'");
            }
        }

        /// <summary>
        /// Execute NX operation (void version)
        /// </summary>
        public void ExecuteNXOperation(string operationName, Action operation)
        {
            ExecuteNXOperation<object>(operationName, () =>
            {
                operation();
                return null;
            });
        }

        // ============================================================
        // REENTRANT LOCK SUPPORT
        // ============================================================

        /// <summary>
        /// Check if current thread holds the lock
        /// </summary>
        public bool IsCurrentThreadLockHolder()
        {
            return _currentThreadId == Thread.CurrentThread.ManagedThreadId;
        }

        /// <summary>
        /// Execute operation if lock already held (reentrant)
        /// </summary>
        public T ExecuteIfLockHeld<T>(string operationName, Func<T> operation)
        {
            if (IsCurrentThreadLockHolder())
            {
                // Already have lock - execute directly
                Logger.Log($"NXThreadSafety: Reentrant call to '{operationName}' (lock already held)");
                return operation();
            }
            else
            {
                // Need to acquire lock
                return ExecuteNXOperation(operationName, operation);
            }
        }

        // ============================================================
        // LOCK VALIDATION
        // ============================================================

        /// <summary>
        /// Validate that lock is held before NX operation
        /// Call this at start of every NX API method
        /// </summary>
        public void ValidateLockHeld(string operationName)
        {
            if (!IsCurrentThreadLockHolder())
            {
                string error = $"CRITICAL: NX operation '{operationName}' called without lock! Thread: {Thread.CurrentThread.ManagedThreadId}";
                Logger.LogError(error);
                throw new InvalidOperationException(error);
            }
        }

        // ============================================================
        // DEADLOCK DETECTION
        // ============================================================

        /// <summary>
        /// Check for potential deadlock
        /// </summary>
        public bool IsDeadlockPossible()
        {
            if (_lockCount > 0)
            {
                TimeSpan lockHeldTime = DateTime.Now - _lockAcquiredTime;
                
                // If lock held for more than 30 seconds, potential deadlock
                if (lockHeldTime.TotalSeconds > 30)
                {
                    Logger.LogWarning($"NXThreadSafety: Potential deadlock - lock held for {lockHeldTime.TotalSeconds:F1}s by thread {_currentThreadId}");
                    return true;
                }
            }
            
            return false;
        }

        /// <summary>
        /// Force release lock (emergency only)
        /// </summary>
        public void ForceReleaseLock()
        {
            Logger.LogWarning("NXThreadSafety: FORCE RELEASING LOCK (emergency)");
            
            try
            {
                if (_lockCount > 0)
                {
                    Monitor.Exit(_nxLock);
                    _lockCount = 0;
                    _currentThreadId = -1;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"NXThreadSafety: Failed to force release lock - {ex.Message}");
            }
        }

        // ============================================================
        // STATISTICS
        // ============================================================

        /// <summary>
        /// Get thread safety statistics
        /// </summary>
        public ThreadSafetyStats GetStats()
        {
            return new ThreadSafetyStats
            {
                TotalLockAcquisitions = _totalLockAcquisitions,
                AverageWaitTime = _totalLockAcquisitions > 0 ? _totalWaitTime / _totalLockAcquisitions : 0,
                MaxWaitTime = _maxWaitTime,
                CurrentLockHolder = _currentThreadId,
                IsLocked = _lockCount > 0,
                LockHeldDuration = _lockCount > 0 ? DateTime.Now - _lockAcquiredTime : TimeSpan.Zero
            };
        }

        /// <summary>
        /// Reset statistics
        /// </summary>
        public void ResetStats()
        {
            _totalLockAcquisitions = 0;
            _totalWaitTime = 0;
            _maxWaitTime = 0;
            Logger.Log("NXThreadSafety: Statistics reset");
        }

        // ============================================================
        // BATCH OPERATIONS
        // ============================================================

        /// <summary>
        /// Execute multiple operations in single lock acquisition
        /// PERFORMANCE: Reduces lock overhead for batch operations
        /// </summary>
        public void ExecuteBatch(string batchName, Action[] operations)
        {
            ExecuteNXOperation(batchName, () =>
            {
                Logger.Log($"NXThreadSafety: Executing batch '{batchName}' with {operations.Length} operations");
                
                for (int i = 0; i < operations.Length; i++)
                {
                    try
                    {
                        operations[i]();
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError($"NXThreadSafety: Batch operation {i + 1}/{operations.Length} failed - {ex.Message}");
                        throw;
                    }
                }
                
                Logger.Log($"NXThreadSafety: Batch '{batchName}' completed successfully");
            });
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public class ThreadSafetyStats
    {
        public int TotalLockAcquisitions { get; set; }
        public int AverageWaitTime { get; set; }
        public int MaxWaitTime { get; set; }
        public int CurrentLockHolder { get; set; }
        public bool IsLocked { get; set; }
        public TimeSpan LockHeldDuration { get; set; }

        public override string ToString()
        {
            return $"Locks: {TotalLockAcquisitions}, Avg wait: {AverageWaitTime}ms, Max wait: {MaxWaitTime}ms, Locked: {IsLocked}";
        }
    }
}
