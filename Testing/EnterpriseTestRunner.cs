using System;
using System.IO;
using System.Text;

namespace NXCadAgent.Testing
{
    public class EnterpriseTestRunner
    {
        private readonly StressTest _stressTest;
        private readonly MemoryMonitor _memoryMonitor;
        private readonly PerformanceTracker _performanceTracker;
        private readonly FailureInjector _failureInjector;

        public EnterpriseTestRunner()
        {
            _stressTest = new StressTest();
            _memoryMonitor = new MemoryMonitor(500);
            _performanceTracker = new PerformanceTracker();
            _failureInjector = new FailureInjector();
        }

        public EnterpriseTestReport RunFullTest(int commandCount = 100, double failureRate = 0.1)
        {
            Console.WriteLine("===========================================");
            Console.WriteLine("ENTERPRISE TEST SUITE - STARTING");
            Console.WriteLine("===========================================\n");

            _memoryMonitor.Start();
            
            var stressReport = _stressTest.Run(commandCount, failureRate);
            
            _memoryMonitor.Stop();
            var memoryReport = _memoryMonitor.GetReport();
            var performanceReport = _performanceTracker.GetReport();

            var report = new EnterpriseTestReport
            {
                StressTest = stressReport,
                Memory = memoryReport,
                Performance = performanceReport,
                Timestamp = DateTime.Now,
                Passed = EvaluateResults(stressReport, memoryReport)
            };

            Console.WriteLine("\n===========================================");
            Console.WriteLine("ENTERPRISE TEST SUITE - COMPLETED");
            Console.WriteLine("===========================================");
            Console.WriteLine(report);

            SaveReport(report);

            return report;
        }

        private bool EvaluateResults(StressTestReport stress, MemoryReport memory)
        {
            var checks = new StringBuilder();
            bool passed = true;

            // Check success rate
            if (stress.SuccessRate < 0.85)
            {
                checks.AppendLine("❌ FAIL: Success rate below 85%");
                passed = false;
            }
            else
            {
                checks.AppendLine("✓ PASS: Success rate acceptable");
            }

            // Check performance
            if (stress.AverageDuration.TotalMilliseconds > 5000)
            {
                checks.AppendLine("❌ FAIL: Average duration exceeds 5 seconds");
                passed = false;
            }
            else
            {
                checks.AppendLine("✓ PASS: Performance acceptable");
            }

            // Check memory leaks
            if (memory.HasLeak)
            {
                checks.AppendLine("❌ FAIL: Memory leak detected");
                passed = false;
            }
            else
            {
                checks.AppendLine("✓ PASS: No memory leaks");
            }

            // Check memory growth
            if (memory.MemoryGrowth > 100 * 1024 * 1024) // 100 MB
            {
                checks.AppendLine("❌ FAIL: Excessive memory growth (>100MB)");
                passed = false;
            }
            else
            {
                checks.AppendLine("✓ PASS: Memory growth acceptable");
            }

            Console.WriteLine("\n" + checks.ToString());
            return passed;
        }

        private void SaveReport(EnterpriseTestReport report)
        {
            var filename = $"enterprise_test_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            File.WriteAllText(filename, report.ToString());
            Console.WriteLine($"\nReport saved: {filename}");
        }
    }

    public class EnterpriseTestReport
    {
        public StressTestReport StressTest { get; set; }
        public MemoryReport Memory { get; set; }
        public PerformanceReport Performance { get; set; }
        public DateTime Timestamp { get; set; }
        public bool Passed { get; set; }

        public override string ToString()
        {
            return $@"
===========================================
ENTERPRISE TEST REPORT
===========================================
Timestamp: {Timestamp}
Overall Result: {(Passed ? "✓ PASSED" : "❌ FAILED")}

{StressTest}
{Memory}
{Performance}

===========================================
ENTERPRISE READINESS: {(Passed ? "CERTIFIED" : "NEEDS ATTENTION")}
===========================================
";
        }
    }
}
