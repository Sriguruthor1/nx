using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// STEP 10: Performance Tracker
    /// Measures execution time per step and logs slow operations
    /// </summary>
    public class PerformanceTracker
    {
        private static PerformanceTracker _instance;
        private static readonly object _lock = new object();

        private Dictionary<string, List<PerformanceMetric>> _metrics;
        private Dictionary<string, Stopwatch> _activeTimers;
        private double _slowOperationThresholdMs = 500.0; // Log operations > 500ms
        private int _maxMetricsPerOperation = 1000; // Prevent memory bloat

        private PerformanceTracker()
        {
            _metrics = new Dictionary<string, List<PerformanceMetric>>();
            _activeTimers = new Dictionary<string, Stopwatch>();
        }

        public static PerformanceTracker Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new PerformanceTracker();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // OPERATION TIMING
        // ============================================================

        /// <summary>
        /// Start timing an operation
        /// </summary>
        public void StartOperation(string operationName)
        {
            if (string.IsNullOrEmpty(operationName))
                return;

            lock (_lock)
            {
                if (_activeTimers.ContainsKey(operationName))
                {
                    Logger.LogWarning($"Performance: Operation '{operationName}' already being timed");
                    return;
                }

                Stopwatch sw = Stopwatch.StartNew();
                _activeTimers[operationName] = sw;
                Logger.Log($"Performance: Started timing '{operationName}'");
            }
        }

        /// <summary>
        /// Stop timing an operation and record metric
        /// </summary>
        public PerformanceMetric StopOperation(string operationName, bool success = true, string details = null)
        {
            if (string.IsNullOrEmpty(operationName))
                return null;

            lock (_lock)
            {
                if (!_activeTimers.ContainsKey(operationName))
                {
                    Logger.LogWarning($"Performance: Operation '{operationName}' was not being timed");
                    return null;
                }

                Stopwatch sw = _activeTimers[operationName];
                sw.Stop();
                _activeTimers.Remove(operationName);

                PerformanceMetric metric = new PerformanceMetric
                {
                    OperationName = operationName,
                    StartTime = DateTime.Now - sw.Elapsed,
                    Duration = sw.Elapsed.TotalMilliseconds,
                    Success = success,
                    Details = details
                };

                // Record metric
                if (!_metrics.ContainsKey(operationName))
                {
                    _metrics[operationName] = new List<PerformanceMetric>();
                }

                // Prevent memory bloat - keep only recent metrics
                if (_metrics[operationName].Count >= _maxMetricsPerOperation)
                {
                    _metrics[operationName].RemoveAt(0);
                }

                _metrics[operationName].Add(metric);

                // Log slow operations
                if (metric.Duration > _slowOperationThresholdMs)
                {
                    Logger.LogWarning($"Performance: SLOW operation '{operationName}' took {metric.Duration:F2}ms (threshold: {_slowOperationThresholdMs}ms)");
                }
                else
                {
                    Logger.Log($"Performance: Completed '{operationName}' in {metric.Duration:F2}ms");
                }

                return metric;
            }
        }

        /// <summary>
        /// Time an operation with automatic start/stop
        /// </summary>
        public T TimeOperation<T>(string operationName, Func<T> operation)
        {
            StartOperation(operationName);
            try
            {
                T result = operation();
                StopOperation(operationName, success: true);
                return result;
            }
            catch (Exception ex)
            {
                StopOperation(operationName, success: false, details: ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Time an operation (void version)
        /// </summary>
        public void TimeOperation(string operationName, Action operation)
        {
            StartOperation(operationName);
            try
            {
                operation();
                StopOperation(operationName, success: true);
            }
            catch (Exception ex)
            {
                StopOperation(operationName, success: false, details: ex.Message);
                throw;
            }
        }

        // ============================================================
        // STATISTICS
        // ============================================================

        /// <summary>
        /// Get statistics for an operation
        /// </summary>
        public OperationStats GetOperationStats(string operationName)
        {
            lock (_lock)
            {
                if (!_metrics.ContainsKey(operationName) || _metrics[operationName].Count == 0)
                {
                    return new OperationStats
                    {
                        OperationName = operationName,
                        ExecutionCount = 0
                    };
                }

                List<PerformanceMetric> metrics = _metrics[operationName];
                List<double> durations = metrics.Select(m => m.Duration).ToList();

                OperationStats stats = new OperationStats
                {
                    OperationName = operationName,
                    ExecutionCount = metrics.Count,
                    SuccessCount = metrics.Count(m => m.Success),
                    FailureCount = metrics.Count(m => !m.Success),
                    AverageDuration = durations.Average(),
                    MinDuration = durations.Min(),
                    MaxDuration = durations.Max(),
                    MedianDuration = CalculateMedian(durations),
                    P95Duration = CalculatePercentile(durations, 95),
                    P99Duration = CalculatePercentile(durations, 99),
                    SlowOperationCount = metrics.Count(m => m.Duration > _slowOperationThresholdMs)
                };

                return stats;
            }
        }

        /// <summary>
        /// Get statistics for all operations
        /// </summary>
        public List<OperationStats> GetAllStats()
        {
            lock (_lock)
            {
                List<OperationStats> allStats = new List<OperationStats>();

                foreach (string operationName in _metrics.Keys)
                {
                    allStats.Add(GetOperationStats(operationName));
                }

                return allStats.OrderByDescending(s => s.AverageDuration).ToList();
            }
        }

        /// <summary>
        /// Get performance report
        /// </summary>
        public PerformanceReport GetReport()
        {
            lock (_lock)
            {
                PerformanceReport report = new PerformanceReport
                {
                    ReportTime = DateTime.Now,
                    TotalOperations = _metrics.Values.Sum(list => list.Count),
                    UniqueOperations = _metrics.Keys.Count,
                    OperationStats = GetAllStats()
                };

                // Calculate overall stats
                List<double> allDurations = _metrics.Values
                    .SelectMany(list => list)
                    .Select(m => m.Duration)
                    .ToList();

                if (allDurations.Count > 0)
                {
                    report.OverallAverageDuration = allDurations.Average();
                    report.OverallMinDuration = allDurations.Min();
                    report.OverallMaxDuration = allDurations.Max();
                    report.TotalSlowOperations = _metrics.Values
                        .SelectMany(list => list)
                        .Count(m => m.Duration > _slowOperationThresholdMs);
                }

                return report;
            }
        }

        // ============================================================
        // SLOW OPERATION DETECTION
        // ============================================================

        /// <summary>
        /// Get list of slow operations
        /// </summary>
        public List<PerformanceMetric> GetSlowOperations(int topN = 10)
        {
            lock (_lock)
            {
                return _metrics.Values
                    .SelectMany(list => list)
                    .Where(m => m.Duration > _slowOperationThresholdMs)
                    .OrderByDescending(m => m.Duration)
                    .Take(topN)
                    .ToList();
            }
        }

        /// <summary>
        /// Set slow operation threshold
        /// </summary>
        public void SetSlowOperationThreshold(double thresholdMs)
        {
            _slowOperationThresholdMs = thresholdMs;
            Logger.Log($"Performance: Slow operation threshold set to {thresholdMs}ms");
        }

        // ============================================================
        // HELPER METHODS
        // ============================================================

        private double CalculateMedian(List<double> values)
        {
            if (values.Count == 0) return 0;

            List<double> sorted = values.OrderBy(v => v).ToList();
            int mid = sorted.Count / 2;

            if (sorted.Count % 2 == 0)
            {
                return (sorted[mid - 1] + sorted[mid]) / 2.0;
            }
            else
            {
                return sorted[mid];
            }
        }

        private double CalculatePercentile(List<double> values, int percentile)
        {
            if (values.Count == 0) return 0;

            List<double> sorted = values.OrderBy(v => v).ToList();
            int index = (int)Math.Ceiling(percentile / 100.0 * sorted.Count) - 1;
            index = Math.Max(0, Math.Min(sorted.Count - 1, index));

            return sorted[index];
        }

        // ============================================================
        // MANAGEMENT
        // ============================================================

        /// <summary>
        /// Clear all metrics
        /// </summary>
        public void ClearMetrics()
        {
            lock (_lock)
            {
                _metrics.Clear();
                Logger.Log("Performance: All metrics cleared");
            }
        }

        /// <summary>
        /// Clear metrics for specific operation
        /// </summary>
        public void ClearMetrics(string operationName)
        {
            lock (_lock)
            {
                if (_metrics.ContainsKey(operationName))
                {
                    _metrics.Remove(operationName);
                    Logger.Log($"Performance: Metrics cleared for '{operationName}'");
                }
            }
        }

        /// <summary>
        /// Export metrics to CSV
        /// </summary>
        public string ExportToCSV()
        {
            lock (_lock)
            {
                System.Text.StringBuilder csv = new System.Text.StringBuilder();
                csv.AppendLine("Operation,StartTime,Duration(ms),Success,Details");

                foreach (var kvp in _metrics)
                {
                    foreach (var metric in kvp.Value)
                    {
                        csv.AppendLine($"{metric.OperationName},{metric.StartTime:yyyy-MM-dd HH:mm:ss.fff},{metric.Duration:F2},{metric.Success},{metric.Details}");
                    }
                }

                return csv.ToString();
            }
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public class PerformanceMetric
    {
        public string OperationName { get; set; }
        public DateTime StartTime { get; set; }
        public double Duration { get; set; }
        public bool Success { get; set; }
        public string Details { get; set; }

        public override string ToString()
        {
            return $"{OperationName}: {Duration:F2}ms ({(Success ? "Success" : "Failed")})";
        }
    }

    public class OperationStats
    {
        public string OperationName { get; set; }
        public int ExecutionCount { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public double AverageDuration { get; set; }
        public double MinDuration { get; set; }
        public double MaxDuration { get; set; }
        public double MedianDuration { get; set; }
        public double P95Duration { get; set; }
        public double P99Duration { get; set; }
        public int SlowOperationCount { get; set; }

        public double SuccessRate => ExecutionCount > 0 ? (SuccessCount / (double)ExecutionCount) * 100 : 0;

        public override string ToString()
        {
            return $"{OperationName}: Avg={AverageDuration:F2}ms, Count={ExecutionCount}, Success={SuccessRate:F1}%";
        }
    }

    public class PerformanceReport
    {
        public DateTime ReportTime { get; set; }
        public int TotalOperations { get; set; }
        public int UniqueOperations { get; set; }
        public double OverallAverageDuration { get; set; }
        public double OverallMinDuration { get; set; }
        public double OverallMaxDuration { get; set; }
        public int TotalSlowOperations { get; set; }
        public List<OperationStats> OperationStats { get; set; }

        public PerformanceReport()
        {
            OperationStats = new List<OperationStats>();
        }

        public override string ToString()
        {
            return $"Performance Report: {TotalOperations} operations, {UniqueOperations} unique, Avg={OverallAverageDuration:F2}ms, Slow={TotalSlowOperations}";
        }
    }
}
