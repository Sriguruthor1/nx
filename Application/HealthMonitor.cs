using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NXOpen;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// STEP 10: Health Monitor
    /// Monitors NX session health, memory usage, and error rates
    /// Provides real-time system health status
    /// </summary>
    public class HealthMonitor
    {
        private static HealthMonitor _instance;
        private static readonly object _lock = new object();

        private List<HealthCheck> _healthHistory;
        private List<ErrorRecord> _errorHistory;
        private DateTime _startTime;
        private int _maxHistorySize = 1000;
        
        // Thresholds
        private double _memoryWarningThresholdMB = 500;
        private double _memoryCriticalThresholdMB = 1000;
        private double _errorRateWarningThreshold = 0.05; // 5%
        private double _errorRateCriticalThreshold = 0.10; // 10%

        private HealthMonitor()
        {
            _healthHistory = new List<HealthCheck>();
            _errorHistory = new List<ErrorRecord>();
            _startTime = DateTime.Now;
        }

        public static HealthMonitor Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new HealthMonitor();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // HEALTH CHECKS
        // ============================================================

        /// <summary>
        /// Perform comprehensive health check
        /// </summary>
        public HealthCheckResult PerformHealthCheck()
        {
            Logger.Log("HealthMonitor: Performing health check...");

            HealthCheckResult result = new HealthCheckResult
            {
                CheckTime = DateTime.Now,
                Uptime = DateTime.Now - _startTime
            };

            try
            {
                // Check NX session
                result.NXSessionHealth = CheckNXSession();
                
                // Check memory
                result.MemoryHealth = CheckMemory();
                
                // Check error rate
                result.ErrorRateHealth = CheckErrorRate();
                
                // Check performance
                result.PerformanceHealth = CheckPerformance();
                
                // Overall health
                result.OverallHealth = DetermineOverallHealth(result);
                
                // Record in history
                RecordHealthCheck(result);
                
                Logger.Log($"HealthMonitor: Health check complete - Status: {result.OverallHealth}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"HealthMonitor: Health check failed - {ex.Message}");
                result.OverallHealth = HealthStatus.Critical;
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        private HealthStatus CheckNXSession()
        {
            try
            {
                Session session = NXSession.Instance.GetSession();
                
                if (session == null)
                {
                    Logger.LogWarning("HealthMonitor: NX session is null");
                    return HealthStatus.Critical;
                }

                Part workPart = session.Parts?.Work;
                
                if (workPart == null)
                {
                    Logger.LogWarning("HealthMonitor: No work part loaded");
                    return HealthStatus.Warning;
                }

                // Check if session is responsive
                string partName = workPart.Name;
                
                Logger.Log($"HealthMonitor: NX session healthy (Work part: {partName})");
                return HealthStatus.Healthy;
            }
            catch (Exception ex)
            {
                Logger.LogError($"HealthMonitor: NX session check failed - {ex.Message}");
                return HealthStatus.Critical;
            }
        }

        private HealthStatus CheckMemory()
        {
            try
            {
                double memoryMB = GC.GetTotalMemory(false) / (1024.0 * 1024.0);
                
                Logger.Log($"HealthMonitor: Memory usage: {memoryMB:F2}MB");

                if (memoryMB > _memoryCriticalThresholdMB)
                {
                    Logger.LogWarning($"HealthMonitor: CRITICAL memory usage: {memoryMB:F2}MB (threshold: {_memoryCriticalThresholdMB}MB)");
                    return HealthStatus.Critical;
                }
                else if (memoryMB > _memoryWarningThresholdMB)
                {
                    Logger.LogWarning($"HealthMonitor: HIGH memory usage: {memoryMB:F2}MB (threshold: {_memoryWarningThresholdMB}MB)");
                    return HealthStatus.Warning;
                }
                else
                {
                    return HealthStatus.Healthy;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"HealthMonitor: Memory check failed - {ex.Message}");
                return HealthStatus.Unknown;
            }
        }

        private HealthStatus CheckErrorRate()
        {
            try
            {
                // Calculate error rate from last hour
                DateTime oneHourAgo = DateTime.Now - TimeSpan.FromHours(1);
                List<ErrorRecord> recentErrors = _errorHistory
                    .Where(e => e.Timestamp > oneHourAgo)
                    .ToList();

                if (recentErrors.Count == 0)
                {
                    Logger.Log("HealthMonitor: No recent errors");
                    return HealthStatus.Healthy;
                }

                // Get total operations from performance tracker
                PerformanceTracker perfTracker = PerformanceTracker.Instance;
                PerformanceReport perfReport = perfTracker.GetReport();
                
                int totalOps = perfReport.TotalOperations;
                if (totalOps == 0)
                {
                    return HealthStatus.Healthy;
                }

                double errorRate = recentErrors.Count / (double)totalOps;
                
                Logger.Log($"HealthMonitor: Error rate: {errorRate * 100:F2}% ({recentErrors.Count} errors in {totalOps} operations)");

                if (errorRate > _errorRateCriticalThreshold)
                {
                    Logger.LogWarning($"HealthMonitor: CRITICAL error rate: {errorRate * 100:F2}%");
                    return HealthStatus.Critical;
                }
                else if (errorRate > _errorRateWarningThreshold)
                {
                    Logger.LogWarning($"HealthMonitor: HIGH error rate: {errorRate * 100:F2}%");
                    return HealthStatus.Warning;
                }
                else
                {
                    return HealthStatus.Healthy;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"HealthMonitor: Error rate check failed - {ex.Message}");
                return HealthStatus.Unknown;
            }
        }

        private HealthStatus CheckPerformance()
        {
            try
            {
                PerformanceTracker perfTracker = PerformanceTracker.Instance;
                PerformanceReport report = perfTracker.GetReport();

                if (report.TotalOperations == 0)
                {
                    return HealthStatus.Healthy;
                }

                // Check for slow operations
                double slowOpPercentage = (report.TotalSlowOperations / (double)report.TotalOperations) * 100;
                
                Logger.Log($"HealthMonitor: Slow operations: {slowOpPercentage:F1}% ({report.TotalSlowOperations}/{report.TotalOperations})");

                if (slowOpPercentage > 20)
                {
                    Logger.LogWarning($"HealthMonitor: HIGH percentage of slow operations: {slowOpPercentage:F1}%");
                    return HealthStatus.Warning;
                }
                else
                {
                    return HealthStatus.Healthy;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"HealthMonitor: Performance check failed - {ex.Message}");
                return HealthStatus.Unknown;
            }
        }

        private HealthStatus DetermineOverallHealth(HealthCheckResult result)
        {
            // Overall health is worst of all checks
            List<HealthStatus> statuses = new List<HealthStatus>
            {
                result.NXSessionHealth,
                result.MemoryHealth,
                result.ErrorRateHealth,
                result.PerformanceHealth
            };

            if (statuses.Contains(HealthStatus.Critical))
                return HealthStatus.Critical;
            if (statuses.Contains(HealthStatus.Warning))
                return HealthStatus.Warning;
            if (statuses.Contains(HealthStatus.Unknown))
                return HealthStatus.Unknown;
            
            return HealthStatus.Healthy;
        }

        // ============================================================
        // ERROR TRACKING
        // ============================================================

        /// <summary>
        /// Record an error
        /// </summary>
        public void RecordError(string operation, string errorMessage, Exception exception = null)
        {
            lock (_lock)
            {
                ErrorRecord record = new ErrorRecord
                {
                    Timestamp = DateTime.Now,
                    Operation = operation,
                    ErrorMessage = errorMessage,
                    ExceptionType = exception?.GetType().Name,
                    StackTrace = exception?.StackTrace
                };

                _errorHistory.Add(record);

                // Prevent memory bloat
                if (_errorHistory.Count > _maxHistorySize)
                {
                    _errorHistory.RemoveAt(0);
                }

                Logger.LogError($"HealthMonitor: Error recorded - {operation}: {errorMessage}");
            }
        }

        /// <summary>
        /// Get recent errors
        /// </summary>
        public List<ErrorRecord> GetRecentErrors(int count = 10)
        {
            lock (_lock)
            {
                return _errorHistory
                    .OrderByDescending(e => e.Timestamp)
                    .Take(count)
                    .ToList();
            }
        }

        /// <summary>
        /// Get error statistics
        /// </summary>
        public ErrorStats GetErrorStats()
        {
            lock (_lock)
            {
                DateTime oneHourAgo = DateTime.Now - TimeSpan.FromHours(1);
                DateTime oneDayAgo = DateTime.Now - TimeSpan.FromDays(1);

                return new ErrorStats
                {
                    TotalErrors = _errorHistory.Count,
                    ErrorsLastHour = _errorHistory.Count(e => e.Timestamp > oneHourAgo),
                    ErrorsLastDay = _errorHistory.Count(e => e.Timestamp > oneDayAgo),
                    MostCommonError = _errorHistory
                        .GroupBy(e => e.ErrorMessage)
                        .OrderByDescending(g => g.Count())
                        .FirstOrDefault()?.Key
                };
            }
        }

        // ============================================================
        // HISTORY
        // ============================================================

        private void RecordHealthCheck(HealthCheckResult result)
        {
            lock (_lock)
            {
                HealthCheck check = new HealthCheck
                {
                    Timestamp = result.CheckTime,
                    OverallHealth = result.OverallHealth,
                    MemoryMB = GC.GetTotalMemory(false) / (1024.0 * 1024.0)
                };

                _healthHistory.Add(check);

                // Prevent memory bloat
                if (_healthHistory.Count > _maxHistorySize)
                {
                    _healthHistory.RemoveAt(0);
                }
            }
        }

        /// <summary>
        /// Get health history
        /// </summary>
        public List<HealthCheck> GetHealthHistory(int count = 100)
        {
            lock (_lock)
            {
                return _healthHistory
                    .OrderByDescending(h => h.Timestamp)
                    .Take(count)
                    .ToList();
            }
        }

        // ============================================================
        // SYSTEM INFO
        // ============================================================

        /// <summary>
        /// Get system information
        /// </summary>
        public SystemInfo GetSystemInfo()
        {
            SystemInfo info = new SystemInfo
            {
                Uptime = DateTime.Now - _startTime,
                ProcessMemoryMB = GC.GetTotalMemory(false) / (1024.0 * 1024.0),
                TotalErrors = _errorHistory.Count,
                HealthCheckCount = _healthHistory.Count
            };

            try
            {
                Session session = NXSession.Instance.GetSession();
                Part workPart = session?.Parts?.Work;

                if (workPart != null)
                {
                    info.WorkPartName = workPart.Name;
                    info.FeatureCount = workPart.Features.ToArray().Length;
                    info.BodyCount = workPart.Bodies.ToArray().Length;
                }

                // Get cache stats
                NXObjectCache cache = NXObjectCache.Instance;
                CacheStats cacheStats = cache.GetStats();
                info.CacheHitRate = cacheStats.HitRate;

                // Get performance stats
                PerformanceTracker perfTracker = PerformanceTracker.Instance;
                PerformanceReport perfReport = perfTracker.GetReport();
                info.TotalOperations = perfReport.TotalOperations;
                info.AverageOperationDuration = perfReport.OverallAverageDuration;
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"HealthMonitor: Failed to get full system info - {ex.Message}");
            }

            return info;
        }

        // ============================================================
        // CONFIGURATION
        // ============================================================

        /// <summary>
        /// Set memory thresholds
        /// </summary>
        public void SetMemoryThresholds(double warningMB, double criticalMB)
        {
            _memoryWarningThresholdMB = warningMB;
            _memoryCriticalThresholdMB = criticalMB;
            Logger.Log($"HealthMonitor: Memory thresholds set - Warning: {warningMB}MB, Critical: {criticalMB}MB");
        }

        /// <summary>
        /// Set error rate thresholds
        /// </summary>
        public void SetErrorRateThresholds(double warningRate, double criticalRate)
        {
            _errorRateWarningThreshold = warningRate;
            _errorRateCriticalThreshold = criticalRate;
            Logger.Log($"HealthMonitor: Error rate thresholds set - Warning: {warningRate * 100}%, Critical: {criticalRate * 100}%");
        }

        /// <summary>
        /// Clear all history
        /// </summary>
        public void ClearHistory()
        {
            lock (_lock)
            {
                _healthHistory.Clear();
                _errorHistory.Clear();
                Logger.Log("HealthMonitor: All history cleared");
            }
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public enum HealthStatus
    {
        Healthy,
        Warning,
        Critical,
        Unknown
    }

    public class HealthCheckResult
    {
        public DateTime CheckTime { get; set; }
        public TimeSpan Uptime { get; set; }
        public HealthStatus OverallHealth { get; set; }
        public HealthStatus NXSessionHealth { get; set; }
        public HealthStatus MemoryHealth { get; set; }
        public HealthStatus ErrorRateHealth { get; set; }
        public HealthStatus PerformanceHealth { get; set; }
        public string ErrorMessage { get; set; }

        public override string ToString()
        {
            return $"Health: {OverallHealth} (Session: {NXSessionHealth}, Memory: {MemoryHealth}, Errors: {ErrorRateHealth}, Perf: {PerformanceHealth})";
        }
    }

    public class HealthCheck
    {
        public DateTime Timestamp { get; set; }
        public HealthStatus OverallHealth { get; set; }
        public double MemoryMB { get; set; }
    }

    public class ErrorRecord
    {
        public DateTime Timestamp { get; set; }
        public string Operation { get; set; }
        public string ErrorMessage { get; set; }
        public string ExceptionType { get; set; }
        public string StackTrace { get; set; }

        public override string ToString()
        {
            return $"[{Timestamp:HH:mm:ss}] {Operation}: {ErrorMessage}";
        }
    }

    public class ErrorStats
    {
        public int TotalErrors { get; set; }
        public int ErrorsLastHour { get; set; }
        public int ErrorsLastDay { get; set; }
        public string MostCommonError { get; set; }

        public override string ToString()
        {
            return $"Errors: {TotalErrors} total, {ErrorsLastHour} last hour, {ErrorsLastDay} last day";
        }
    }

    public class SystemInfo
    {
        public TimeSpan Uptime { get; set; }
        public double ProcessMemoryMB { get; set; }
        public int TotalErrors { get; set; }
        public int HealthCheckCount { get; set; }
        public string WorkPartName { get; set; }
        public int FeatureCount { get; set; }
        public int BodyCount { get; set; }
        public double CacheHitRate { get; set; }
        public int TotalOperations { get; set; }
        public double AverageOperationDuration { get; set; }

        public override string ToString()
        {
            return $"System: Uptime={Uptime.TotalHours:F1}h, Memory={ProcessMemoryMB:F2}MB, Errors={TotalErrors}, Ops={TotalOperations}";
        }
    }
}
