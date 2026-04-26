using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NXCadAgent.Testing
{
    public class StressTest
    {
        private readonly Random _random = new Random();
        private readonly List<TestResult> _results = new List<TestResult>();
        
        private static readonly string[] TestCommands = new[]
        {
            "create plate 100x50x10",
            "create plate 200x100x5",
            "create hole diameter 10",
            "create hole diameter 20",
            "create cylinder 30x100",
            "create cylinder 50x200",
            "create fillet radius 5",
            "create fillet radius 10",
            "create chamfer distance 3",
            "create chamfer distance 5",
            "plate 100x50x10 with 4 holes",
            "cylinder 40x80 with pattern 3x3"
        };

        public StressTestReport Run(int commandCount = 100, double failureRate = 0.1)
        {
            Console.WriteLine($"Starting stress test: {commandCount} commands, {failureRate:P0} failure injection");
            
            var stopwatch = Stopwatch.StartNew();
            var startMemory = GC.GetTotalMemory(true);
            
            for (int i = 0; i < commandCount; i++)
            {
                var command = TestCommands[_random.Next(TestCommands.Length)];
                var shouldFail = _random.NextDouble() < failureRate;
                
                ExecuteTestCommand(command, shouldFail, i + 1);
                
                if ((i + 1) % 10 == 0)
                {
                    Console.WriteLine($"Progress: {i + 1}/{commandCount}");
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
            }
            
            stopwatch.Stop();
            var endMemory = GC.GetTotalMemory(true);
            
            return new StressTestReport
            {
                TotalCommands = commandCount,
                SuccessCount = _results.Count(r => r.Success),
                FailureCount = _results.Count(r => !r.Success),
                TotalDuration = stopwatch.Elapsed,
                AverageDuration = TimeSpan.FromMilliseconds(_results.Average(r => r.Duration.TotalMilliseconds)),
                MinDuration = _results.Min(r => r.Duration),
                MaxDuration = _results.Max(r => r.Duration),
                MemoryDelta = endMemory - startMemory,
                StartMemory = startMemory,
                EndMemory = endMemory,
                Results = _results.ToList()
            };
        }

        private void ExecuteTestCommand(string command, bool injectFailure, int iteration)
        {
            var sw = Stopwatch.StartNew();
            var memBefore = GC.GetTotalMemory(false);
            
            try
            {
                if (injectFailure)
                {
                    throw new InvalidOperationException($"Injected failure for testing (iteration {iteration})");
                }
                
                // Simulate command execution
                Thread.Sleep(_random.Next(10, 100));
                
                sw.Stop();
                var memAfter = GC.GetTotalMemory(false);
                
                _results.Add(new TestResult
                {
                    Command = command,
                    Success = true,
                    Duration = sw.Elapsed,
                    MemoryUsed = memAfter - memBefore,
                    Iteration = iteration
                });
            }
            catch (Exception ex)
            {
                sw.Stop();
                var memAfter = GC.GetTotalMemory(false);
                
                _results.Add(new TestResult
                {
                    Command = command,
                    Success = false,
                    Duration = sw.Elapsed,
                    MemoryUsed = memAfter - memBefore,
                    Error = ex.Message,
                    Iteration = iteration
                });
            }
        }
    }

    public class TestResult
    {
        public string Command { get; set; }
        public bool Success { get; set; }
        public TimeSpan Duration { get; set; }
        public long MemoryUsed { get; set; }
        public string Error { get; set; }
        public int Iteration { get; set; }
    }

    public class StressTestReport
    {
        public int TotalCommands { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public TimeSpan TotalDuration { get; set; }
        public TimeSpan AverageDuration { get; set; }
        public TimeSpan MinDuration { get; set; }
        public TimeSpan MaxDuration { get; set; }
        public long MemoryDelta { get; set; }
        public long StartMemory { get; set; }
        public long EndMemory { get; set; }
        public List<TestResult> Results { get; set; }

        public double SuccessRate => TotalCommands > 0 ? (double)SuccessCount / TotalCommands : 0;
        public double CommandsPerSecond => TotalDuration.TotalSeconds > 0 ? TotalCommands / TotalDuration.TotalSeconds : 0;
        
        public override string ToString()
        {
            return $@"
=== STRESS TEST REPORT ===
Total Commands: {TotalCommands}
Success: {SuccessCount} ({SuccessRate:P1})
Failures: {FailureCount}
Total Duration: {TotalDuration.TotalSeconds:F2}s
Avg Duration: {AverageDuration.TotalMilliseconds:F2}ms
Min/Max: {MinDuration.TotalMilliseconds:F2}ms / {MaxDuration.TotalMilliseconds:F2}ms
Throughput: {CommandsPerSecond:F2} commands/sec
Memory Delta: {MemoryDelta / 1024.0 / 1024.0:F2} MB
Start Memory: {StartMemory / 1024.0 / 1024.0:F2} MB
End Memory: {EndMemory / 1024.0 / 1024.0:F2} MB
";
        }
    }
}
