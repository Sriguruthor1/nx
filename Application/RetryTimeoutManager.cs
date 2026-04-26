using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using NXCadAgent.Core;
using NXCadAgent.Core.Errors;

namespace NXCadAgent.Application
{
    /// <summary>
    /// ENTERPRISE: Retry & Timeout Manager
    /// Retry failed steps (max 2 retries) with timeout per step
    /// Prevents infinite hangs and provides resilience
    /// </summary>
    public class RetryTimeoutManager
    {
        private static RetryTimeoutManager _instance;
        private static readonly object _lock = new object();

        private int _maxRetries = 2;
        private int _defaultTimeoutSeconds = 30;
        private int _totalRetries = 0;
        private int _totalTimeouts = 0;

        private RetryTimeoutManager()
        {
        }

        public static RetryTimeoutManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new RetryTimeoutManager();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // RETRY WITH TIMEOUT
        // ============================================================

        /// <summary>
        /// Execute operation with retry and timeout
        /// </summary>
        public T ExecuteWithRetry<T>(string operationName, Func<T> operation, int timeoutSeconds = 0)
        {
            if (timeoutSeconds == 0)
                timeoutSeconds = _defaultTimeoutSeconds;

            int attempt = 0;
            Exception lastException = null;

            while (attempt <= _maxRetries)
            {
                attempt++;

                try
                {
                    if (attempt > 1)
                    {
                        Logger.LogWarning($"RetryTimeout: Retry attempt {attempt}/{_maxRetries + 1} for '{operationName}'");
                        _totalRetries++;
                    }

                    // Execute with timeout
                    T result = ExecuteWithTimeout(operationName, operation, timeoutSeconds);
                    
                    if (attempt > 1)
                    {
                        Logger.LogSuccess($"RetryTimeout: '{operationName}' succeeded on attempt {attempt}");
                    }

                    return result;
                }
                catch (TimeoutException tex)
                {
                    lastException = tex;
                    _totalTimeouts++;
                    Logger.LogError($"RetryTimeout: '{operationName}' timed out after {timeoutSeconds}s (attempt {attempt}/{_maxRetries + 1})");

                    if (attempt > _maxRetries)
                    {
                        throw new NXExecutionError(operationName, $"Operation timed out after {_maxRetries + 1} attempts");
                    }

                    // Wait before retry (exponential backoff)
                    int waitMs = 1000 * attempt; // 1s, 2s, 3s
                    Logger.Log($"RetryTimeout: Waiting {waitMs}ms before retry...");
                    Thread.Sleep(waitMs);
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    Logger.LogError($"RetryTimeout: '{operationName}' failed - {ex.Message} (attempt {attempt}/{_maxRetries + 1})");

                    if (attempt > _maxRetries)
                    {
                        throw;
                    }

                    // Wait before retry
                    int waitMs = 500 * attempt; // 500ms, 1s, 1.5s
                    Logger.Log($"RetryTimeout: Waiting {waitMs}ms before retry...");
                    Thread.Sleep(waitMs);
                }
            }

            // Should not reach here
            throw lastException ?? new Exception($"Operation '{operationName}' failed after {_maxRetries + 1} attempts");
        }

        /// <summary>
        /// Execute operation (void version)
        /// </summary>
        public void ExecuteWithRetry(string operationName, Action operation, int timeoutSeconds = 0)
        {
            ExecuteWithRetry<object>(operationName, () =>
            {
                operation();
                return null;
            }, timeoutSeconds);
        }

        // ============================================================
        // TIMEOUT EXECUTION
        // ============================================================

        /// <summary>
        /// Execute operation with timeout
        /// </summary>
        private T ExecuteWithTimeout<T>(string operationName, Func<T> operation, int timeoutSeconds)
        {
            Stopwatch sw = Stopwatch.StartNew();
            
            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                Task<T> task = Task.Run(() =>
                {
                    try
                    {
                        return operation();
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError($"RetryTimeout: Task execution failed - {ex.Message}");
                        throw;
                    }
                }, cts.Token);

                if (task.Wait(TimeSpan.FromSeconds(timeoutSeconds)))
                {
                    sw.Stop();
                    Logger.Log($"RetryTimeout: '{operationName}' completed in {sw.Elapsed.TotalSeconds:F2}s");
                    return task.Result;
                }
                else
                {
                    sw.Stop();
                    cts.Cancel();
                    
                    string error = $"Operation '{operationName}' timed out after {timeoutSeconds}s";
                    Logger.LogError($"RetryTimeout: {error}");
                    
                    throw new TimeoutException(error);
                }
            }
        }

        // ============================================================
        // CONFIGURATION
        // ============================================================

        /// <summary>
        /// Set maximum retry attempts
        /// </summary>
        public void SetMaxRetries(int maxRetries)
        {
            if (maxRetries < 0 || maxRetries > 5)
                throw new ArgumentException("Max retries must be between 0 and 5");

            _maxRetries = maxRetries;
            Logger.Log($"RetryTimeout: Max retries set to {maxRetries}");
        }

        /// <summary>
        /// Set default timeout in seconds
        /// </summary>
        public void SetDefaultTimeout(int timeoutSeconds)
        {
            if (timeoutSeconds < 1 || timeoutSeconds > 300)
                throw new ArgumentException("Timeout must be between 1 and 300 seconds");

            _defaultTimeoutSeconds = timeoutSeconds;
            Logger.Log($"RetryTimeout: Default timeout set to {timeoutSeconds}s");
        }

        // ============================================================
        // STATISTICS
        // ============================================================

        /// <summary>
        /// Get retry/timeout statistics
        /// </summary>
        public RetryTimeoutStats GetStats()
        {
            return new RetryTimeoutStats
            {
                MaxRetries = _maxRetries,
                DefaultTimeoutSeconds = _defaultTimeoutSeconds,
                TotalRetries = _totalRetries,
                TotalTimeouts = _totalTimeouts
            };
        }

        /// <summary>
        /// Reset statistics
        /// </summary>
        public void ResetStats()
        {
            _totalRetries = 0;
            _totalTimeouts = 0;
            Logger.Log("RetryTimeout: Statistics reset");
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public class RetryTimeoutStats
    {
        public int MaxRetries { get; set; }
        public int DefaultTimeoutSeconds { get; set; }
        public int TotalRetries { get; set; }
        public int TotalTimeouts { get; set; }

        public override string ToString()
        {
            return $"Retries: {TotalRetries}, Timeouts: {TotalTimeouts}, Max retries: {MaxRetries}, Default timeout: {DefaultTimeoutSeconds}s";
        }
    }
}
