using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace NXCadAgent.Testing
{
    public class PerformanceTracker
    {
        private readonly Dictionary<string, List<PerformanceMetric>> _metrics = new Dictionary<string, List<PerformanceMetric>>();
        private readonly object _lock = new object();

        public IDisposable Track(string operationName)
        {
            return new PerformanceScope(this, operationName);
        }

        internal void RecordMetric(string operation, TimeSpan duration, bool success)
        {
            lock (_lock)
            {
                if (!_metrics.ContainsKey(operation))
                    _metrics[operation] = new List<PerformanceMetric>();

                _metrics[operation].Add(new PerformanceMetric
                {
                    Operation = operation,
                    Duration = duration,
                    Success = success,
                    Timestamp = DateTime.Now
                });
            }
        }

        public PerformanceReport GetReport()
        {
            lock (_lock)
            {
                var allMetrics = _metrics.SelectMany(kvp => kvp.Value).ToList();
                
                if (allMetrics.Count == 0)
                    return new PerformanceReport { HasData = false };

                var operationStats = _metrics.Select(kvp => new OperationStats
                {
                    Operation = kvp.Key,
                    Count = kvp.Value.Count,
                    SuccessCount = kvp.Value.Count(m => m.Success),
                    FailureCount = kvp.Value.Count(m => !m.Success),
                    TotalDuration = TimeSpan.FromMilliseconds(kvp.Value.Sum(m => m.Duration.TotalMilliseconds)),
                    AverageDuration = TimeSpan.FromMilliseconds(kvp.Value.Average(m => m.Duration.TotalMilliseconds)),
                    MinDuration = kvp.Value.Min(m => m.Duration),
                    MaxDuration = kvp.Value.Max(m => m.Duration),
                    P95Duration = CalculatePercentile(kvp.Value.Select(m => m.Duration).ToList(), 0.95),
                    P99Duration = CalculatePercentile(kvp.Value.Select(m => m.Duration).ToList(), 0.99)
                }).ToList();

                return new PerformanceReport
                {
                    HasData = true,
                    TotalOperations = allMetrics.Count,
                    SuccessCount = allMetrics.Count(m => m.Success),
                    FailureCount = allMetrics.Count(m => !m.Success),
                    TotalDuration = TimeSpan.FromMilliseconds(allMetrics.Sum(m => m.Duration.TotalMilliseconds)),
                    AverageDuration = TimeSpan.FromMilliseconds(allMetrics.Average(m => m.Duration.TotalMilliseconds)),
                    OperationStats = operationStats,
                    Bottlenecks = operationStats.OrderByDescending(s => s.TotalDuration).Take(5).ToList()
                };
            }
        }

        private TimeSpan CalculatePercentile(List<TimeSpan> durations, double percentile)
        {
            var sorted = durations.OrderBy(d => d.TotalMilliseconds).ToList();
            int index = (int)Math.Ceiling(sorted.Count * percentile) - 1;
            return sorted[Math.Max(0, Math.Min(index, sorted.Count - 1))];
        }

        private class PerformanceScope : IDisposable
        {
            private readonly PerformanceTracker _tracker;
            private readonly string _operation;
            private readonly Stopwatch _stopwatch;
            private bool _success = true;

            public PerformanceScope(PerformanceTracker tracker, string operation)
            {
                _tracker = tracker;
                _operation = operation;
                _stopwatch = Stopwatch.StartNew();
            }

            public void Fail()
            {
                _success = false;
            }

            public void Dispose()
            {
                _stopwatch.Stop();
                _tracker.RecordMetric(_operation, _stopwatch.Elapsed, _success);
            }
        }
    }

    public class PerformanceMetric
    {
        public string Operation { get; set; }
        public TimeSpan Duration { get; set; }
        public bool Success { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class OperationStats
    {
        public string Operation { get; set; }
        public int Count { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public TimeSpan TotalDuration { get; set; }
        public TimeSpan AverageDuration { get; set; }
        public TimeSpan MinDuration { get; set; }
        public TimeSpan MaxDuration { get; set; }
        public TimeSpan P95Duration { get; set; }
        public TimeSpan P99Duration { get; set; }
        public double SuccessRate => Count > 0 ? (double)SuccessCount / Count : 0;
    }

    public class PerformanceReport
    {
        public bool HasData { get; set; }
        public int TotalOperations { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public TimeSpan TotalDuration { get; set; }
        public TimeSpan AverageDuration { get; set; }
        public List<OperationStats> OperationStats { get; set; }
        public List<OperationStats> Bottlenecks { get; set; }

        public override string ToString()
        {
            if (!HasData) return "No performance data available";

            var report = $@"
=== PERFORMANCE REPORT ===
Total Operations: {TotalOperations}
Success: {SuccessCount} ({(TotalOperations > 0 ? (double)SuccessCount / TotalOperations : 0):P1})
Failures: {FailureCount}
Total Duration: {TotalDuration.TotalSeconds:F2}s
Average Duration: {AverageDuration.TotalMilliseconds:F2}ms

Top 5 Bottlenecks:";

            foreach (var bottleneck in Bottlenecks)
            {
                report += $@"
  {bottleneck.Operation}:
    Count: {bottleneck.Count}, Success: {bottleneck.SuccessRate:P1}
    Avg: {bottleneck.AverageDuration.TotalMilliseconds:F2}ms
    Min/Max: {bottleneck.MinDuration.TotalMilliseconds:F2}ms / {bottleneck.MaxDuration.TotalMilliseconds:F2}ms
    P95/P99: {bottleneck.P95Duration.TotalMilliseconds:F2}ms / {bottleneck.P99Duration.TotalMilliseconds:F2}ms";
            }

            return report;
        }
    }
}
