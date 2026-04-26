using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace NXCadAgent.Testing
{
    public class MemoryMonitor
    {
        private readonly List<MemorySnapshot> _snapshots = new List<MemorySnapshot>();
        private readonly Timer _timer;
        private readonly int _intervalMs;
        private bool _isRunning;

        public MemoryMonitor(int intervalMs = 1000)
        {
            _intervalMs = intervalMs;
            _timer = new Timer(TakeSnapshot, null, Timeout.Infinite, Timeout.Infinite);
        }

        public void Start()
        {
            if (_isRunning) return;
            
            _isRunning = true;
            _snapshots.Clear();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            
            _timer.Change(0, _intervalMs);
        }

        public void Stop()
        {
            _isRunning = false;
            _timer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        private void TakeSnapshot(object state)
        {
            var process = Process.GetCurrentProcess();
            
            _snapshots.Add(new MemorySnapshot
            {
                Timestamp = DateTime.Now,
                ManagedMemory = GC.GetTotalMemory(false),
                WorkingSet = process.WorkingSet64,
                PrivateMemory = process.PrivateMemorySize64,
                Gen0Collections = GC.CollectionCount(0),
                Gen1Collections = GC.CollectionCount(1),
                Gen2Collections = GC.CollectionCount(2)
            });
        }

        public MemoryReport GetReport()
        {
            if (_snapshots.Count == 0)
                return new MemoryReport { HasData = false };

            var first = _snapshots.First();
            var last = _snapshots.Last();
            
            return new MemoryReport
            {
                HasData = true,
                Duration = last.Timestamp - first.Timestamp,
                StartMemory = first.ManagedMemory,
                EndMemory = last.ManagedMemory,
                PeakMemory = _snapshots.Max(s => s.ManagedMemory),
                AverageMemory = (long)_snapshots.Average(s => s.ManagedMemory),
                MemoryGrowth = last.ManagedMemory - first.ManagedMemory,
                WorkingSetGrowth = last.WorkingSet - first.WorkingSet,
                Gen0Collections = last.Gen0Collections - first.Gen0Collections,
                Gen1Collections = last.Gen1Collections - first.Gen1Collections,
                Gen2Collections = last.Gen2Collections - first.Gen2Collections,
                Snapshots = _snapshots.ToList(),
                HasLeak = DetectLeak()
            };
        }

        private bool DetectLeak()
        {
            if (_snapshots.Count < 10) return false;

            var recent = _snapshots.TakeLast(10).ToList();
            var growth = recent.Last().ManagedMemory - recent.First().ManagedMemory;
            var threshold = 10 * 1024 * 1024; // 10 MB growth in 10 samples

            return growth > threshold;
        }
    }

    public class MemorySnapshot
    {
        public DateTime Timestamp { get; set; }
        public long ManagedMemory { get; set; }
        public long WorkingSet { get; set; }
        public long PrivateMemory { get; set; }
        public int Gen0Collections { get; set; }
        public int Gen1Collections { get; set; }
        public int Gen2Collections { get; set; }
    }

    public class MemoryReport
    {
        public bool HasData { get; set; }
        public TimeSpan Duration { get; set; }
        public long StartMemory { get; set; }
        public long EndMemory { get; set; }
        public long PeakMemory { get; set; }
        public long AverageMemory { get; set; }
        public long MemoryGrowth { get; set; }
        public long WorkingSetGrowth { get; set; }
        public int Gen0Collections { get; set; }
        public int Gen1Collections { get; set; }
        public int Gen2Collections { get; set; }
        public List<MemorySnapshot> Snapshots { get; set; }
        public bool HasLeak { get; set; }

        public override string ToString()
        {
            if (!HasData) return "No memory data available";

            return $@"
=== MEMORY REPORT ===
Duration: {Duration.TotalSeconds:F2}s
Start Memory: {StartMemory / 1024.0 / 1024.0:F2} MB
End Memory: {EndMemory / 1024.0 / 1024.0:F2} MB
Peak Memory: {PeakMemory / 1024.0 / 1024.0:F2} MB
Average Memory: {AverageMemory / 1024.0 / 1024.0:F2} MB
Memory Growth: {MemoryGrowth / 1024.0 / 1024.0:F2} MB
Working Set Growth: {WorkingSetGrowth / 1024.0 / 1024.0:F2} MB
GC Collections: Gen0={Gen0Collections}, Gen1={Gen1Collections}, Gen2={Gen2Collections}
Leak Detected: {(HasLeak ? "YES - INVESTIGATE!" : "No")}
";
        }
    }
}
