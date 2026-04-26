using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NXCadAgent.AI;
using NXCadAgent.Application;
using NXCadAgent.Core;
using NXCadAgent.Core.Interfaces;
using NXCadAgent.Core.Errors;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// STEP 9: Stress Test Suite
    /// Tests system under heavy load, invalid inputs, and failure scenarios
    /// </summary>
    public class StressTestSuite
    {
        private readonly HybridParser _parser;
        private readonly IWorkflowEngine _workflowEngine;
        private readonly TransactionManager _txMgr;
        private readonly ContextManager _context;
        
        private List<StressTestResult> _results;
        private Stopwatch _stopwatch;

        public StressTestSuite()
        {
            IAIService aiService = new AIService();
            _parser = new HybridParser(aiService, useAIFallback: false); // Regex only for speed
            _workflowEngine = new WorkflowEngine();
            _txMgr = TransactionManager.Instance;
            _context = ContextManager.Instance;
            
            _results = new List<StressTestResult>();
            _stopwatch = new Stopwatch();
        }

        // ============================================================
        // SEQUENTIAL COMMAND STRESS TEST
        // ============================================================

        /// <summary>
        /// Run 100+ sequential commands to test stability
        /// </summary>
        public StressTestReport RunSequentialCommandTest(int commandCount = 100)
        {
            Logger.Log($"========== STRESS TEST: Sequential Commands ({commandCount}) ==========");
            _results.Clear();
            _stopwatch.Restart();

            int successCount = 0;
            int failureCount = 0;
            List<double> executionTimes = new List<double>();

            for (int i = 0; i < commandCount; i++)
            {
                string command = GenerateRandomCommand(i);
                
                Stopwatch cmdTimer = Stopwatch.StartNew();
                StressTestResult result = new StressTestResult
                {
                    TestNumber = i + 1,
                    Command = command,
                    TestType = "Sequential"
                };

                try
                {
                    // Parse and execute
                    List<CadAction> actions = _workflowEngine.ParseMultiStepCommand(command);
                    WorkflowResult wfResult = _workflowEngine.ExecuteWorkflow(actions, $"StressTest_{i}");
                    
                    cmdTimer.Stop();
                    result.Duration = cmdTimer.Elapsed.TotalMilliseconds;
                    result.Success = wfResult.Success;
                    result.Message = wfResult.Success ? "Completed" : wfResult.ErrorMessage;
                    
                    if (wfResult.Success)
                        successCount++;
                    else
                        failureCount++;
                    
                    executionTimes.Add(result.Duration);
                }
                catch (Exception ex)
                {
                    cmdTimer.Stop();
                    result.Duration = cmdTimer.Elapsed.TotalMilliseconds;
                    result.Success = false;
                    result.Message = ex.Message;
                    failureCount++;
                }

                _results.Add(result);
                
                // Log progress every 10 commands
                if ((i + 1) % 10 == 0)
                {
                    Logger.Log($"Progress: {i + 1}/{commandCount} commands executed");
                }
            }

            _stopwatch.Stop();

            StressTestReport report = new StressTestReport
            {
                TestName = "Sequential Commands",
                TotalTests = commandCount,
                SuccessCount = successCount,
                FailureCount = failureCount,
                TotalDuration = _stopwatch.Elapsed.TotalSeconds,
                AverageDuration = executionTimes.Average(),
                MinDuration = executionTimes.Min(),
                MaxDuration = executionTimes.Max(),
                Results = new List<StressTestResult>(_results)
            };

            Logger.LogSuccess($"Sequential test complete: {successCount}/{commandCount} succeeded");
            return report;
        }

        // ============================================================
        // INVALID INPUT STRESS TEST
        // ============================================================

        /// <summary>
        /// Test with random invalid inputs to ensure graceful failure
        /// </summary>
        public StressTestReport RunInvalidInputTest(int testCount = 50)
        {
            Logger.Log($"========== STRESS TEST: Invalid Inputs ({testCount}) ==========");
            _results.Clear();
            _stopwatch.Restart();

            int gracefulFailures = 0;
            int crashes = 0;

            for (int i = 0; i < testCount; i++)
            {
                string invalidCommand = GenerateInvalidCommand(i);
                
                StressTestResult result = new StressTestResult
                {
                    TestNumber = i + 1,
                    Command = invalidCommand,
                    TestType = "InvalidInput"
                };

                Stopwatch cmdTimer = Stopwatch.StartNew();
                
                try
                {
                    List<CadAction> actions = _workflowEngine.ParseMultiStepCommand(invalidCommand);
                    WorkflowResult wfResult = _workflowEngine.ExecuteWorkflow(actions, $"InvalidTest_{i}");
                    
                    cmdTimer.Stop();
                    result.Duration = cmdTimer.Elapsed.TotalMilliseconds;
                    result.Success = false; // Should fail gracefully
                    result.Message = "Graceful failure";
                    gracefulFailures++;
                }
                catch (ValidationError ex)
                {
                    cmdTimer.Stop();
                    result.Duration = cmdTimer.Elapsed.TotalMilliseconds;
                    result.Success = false;
                    result.Message = $"Validation error (expected): {ex.Message}";
                    gracefulFailures++;
                }
                catch (AIParseError ex)
                {
                    cmdTimer.Stop();
                    result.Duration = cmdTimer.Elapsed.TotalMilliseconds;
                    result.Success = false;
                    result.Message = $"Parse error (expected): {ex.Message}";
                    gracefulFailures++;
                }
                catch (Exception ex)
                {
                    cmdTimer.Stop();
                    result.Duration = cmdTimer.Elapsed.TotalMilliseconds;
                    result.Success = false;
                    result.Message = $"CRASH: {ex.Message}";
                    crashes++;
                }

                _results.Add(result);
            }

            _stopwatch.Stop();

            StressTestReport report = new StressTestReport
            {
                TestName = "Invalid Inputs",
                TotalTests = testCount,
                SuccessCount = gracefulFailures,
                FailureCount = crashes,
                TotalDuration = _stopwatch.Elapsed.TotalSeconds,
                Results = new List<StressTestResult>(_results)
            };

            Logger.LogSuccess($"Invalid input test complete: {gracefulFailures} graceful failures, {crashes} crashes");
            return report;
        }

        // ============================================================
        // LARGE ASSEMBLY STRESS TEST
        // ============================================================

        /// <summary>
        /// Test with large assemblies (many features)
        /// </summary>
        public StressTestReport RunLargeAssemblyTest(int featureCount = 50)
        {
            Logger.Log($"========== STRESS TEST: Large Assembly ({featureCount} features) ==========");
            _results.Clear();
            _stopwatch.Restart();

            StressTestResult result = new StressTestResult
            {
                TestNumber = 1,
                Command = $"Create assembly with {featureCount} features",
                TestType = "LargeAssembly"
            };

            try
            {
                // Create base plate
                List<CadAction> actions = new List<CadAction>();
                actions.AddRange(_workflowEngine.ParseMultiStepCommand("create plate 200x200x10"));
                
                // Add many holes
                for (int i = 0; i < featureCount; i++)
                {
                    actions.AddRange(_workflowEngine.ParseMultiStepCommand($"hole diameter {5 + (i % 10)}"));
                }

                WorkflowResult wfResult = _workflowEngine.ExecuteWorkflow(actions, "LargeAssembly");
                
                _stopwatch.Stop();
                result.Duration = _stopwatch.Elapsed.TotalMilliseconds;
                result.Success = wfResult.Success;
                result.Message = wfResult.Success ? 
                    $"Created {featureCount} features successfully" : 
                    wfResult.ErrorMessage;
            }
            catch (Exception ex)
            {
                _stopwatch.Stop();
                result.Duration = _stopwatch.Elapsed.TotalMilliseconds;
                result.Success = false;
                result.Message = $"Failed: {ex.Message}";
            }

            _results.Add(result);

            StressTestReport report = new StressTestReport
            {
                TestName = "Large Assembly",
                TotalTests = 1,
                SuccessCount = result.Success ? 1 : 0,
                FailureCount = result.Success ? 0 : 1,
                TotalDuration = _stopwatch.Elapsed.TotalSeconds,
                Results = new List<StressTestResult>(_results)
            };

            Logger.LogSuccess($"Large assembly test complete: {result.Success}");
            return report;
        }

        // ============================================================
        // FAILURE INJECTION TEST
        // ============================================================

        /// <summary>
        /// Simulate NX failures mid-operation to test rollback
        /// </summary>
        public StressTestReport RunFailureInjectionTest(int testCount = 20)
        {
            Logger.Log($"========== STRESS TEST: Failure Injection ({testCount}) ==========");
            _results.Clear();
            _stopwatch.Restart();

            int successfulRollbacks = 0;
            int failedRollbacks = 0;

            for (int i = 0; i < testCount; i++)
            {
                StressTestResult result = new StressTestResult
                {
                    TestNumber = i + 1,
                    Command = "Simulated failure",
                    TestType = "FailureInjection"
                };

                Stopwatch cmdTimer = Stopwatch.StartNew();
                Transaction tx = null;

                try
                {
                    // Begin transaction
                    tx = _txMgr.BeginTransaction($"FailureTest_{i}");
                    
                    // Create some objects
                    List<CadAction> actions = _workflowEngine.ParseMultiStepCommand("create plate 100x50x10");
                    
                    // Simulate failure at random point
                    if (i % 3 == 0)
                    {
                        throw new NXExecutionError("SimulatedFailure", "Injected failure for testing");
                    }
                    
                    WorkflowResult wfResult = _workflowEngine.ExecuteWorkflow(actions, $"FailureTest_{i}");
                    
                    // Should not reach here if failure injected
                    _txMgr.Commit();
                    
                    cmdTimer.Stop();
                    result.Duration = cmdTimer.Elapsed.TotalMilliseconds;
                    result.Success = true;
                    result.Message = "No failure injected";
                }
                catch (Exception ex)
                {
                    cmdTimer.Stop();
                    result.Duration = cmdTimer.Elapsed.TotalMilliseconds;
                    
                    // Test rollback
                    try
                    {
                        if (_txMgr.IsTransactionActive)
                        {
                            _txMgr.Rollback(ex.Message);
                            result.Success = true;
                            result.Message = "Rollback successful";
                            successfulRollbacks++;
                        }
                        else
                        {
                            result.Success = false;
                            result.Message = "No active transaction to rollback";
                            failedRollbacks++;
                        }
                    }
                    catch (Exception rollbackEx)
                    {
                        result.Success = false;
                        result.Message = $"Rollback failed: {rollbackEx.Message}";
                        failedRollbacks++;
                    }
                }

                _results.Add(result);
            }

            _stopwatch.Stop();

            StressTestReport report = new StressTestReport
            {
                TestName = "Failure Injection",
                TotalTests = testCount,
                SuccessCount = successfulRollbacks,
                FailureCount = failedRollbacks,
                TotalDuration = _stopwatch.Elapsed.TotalSeconds,
                Results = new List<StressTestResult>(_results)
            };

            Logger.LogSuccess($"Failure injection test complete: {successfulRollbacks} successful rollbacks");
            return report;
        }

        // ============================================================
        // HELPER METHODS
        // ============================================================

        private string GenerateRandomCommand(int seed)
        {
            Random rand = new Random(seed);
            int commandType = rand.Next(5);

            switch (commandType)
            {
                case 0:
                    return $"create plate {rand.Next(50, 200)}x{rand.Next(50, 200)}x{rand.Next(5, 20)}";
                case 1:
                    return $"hole diameter {rand.Next(5, 20)}";
                case 2:
                    return $"fillet radius {rand.Next(1, 5)}";
                case 3:
                    return $"chamfer distance {rand.Next(1, 3)}";
                case 4:
                    return $"create plate {rand.Next(100, 150)}x{rand.Next(50, 100)}x{rand.Next(10, 15)} with holes";
                default:
                    return "create plate 100x50x10";
            }
        }

        private string GenerateInvalidCommand(int seed)
        {
            Random rand = new Random(seed);
            int invalidType = rand.Next(10);

            switch (invalidType)
            {
                case 0: return "create plate -100x50x10"; // Negative dimension
                case 1: return "create plate 0x0x0"; // Zero dimensions
                case 2: return "create plate"; // Missing dimensions
                case 3: return "hole diameter -10"; // Negative diameter
                case 4: return "fillet radius 0"; // Zero radius
                case 5: return ""; // Empty command
                case 6: return "asdfghjkl"; // Gibberish
                case 7: return "create plate 999999x999999x999999"; // Huge dimensions
                case 8: return "create plate abc def ghi"; // Non-numeric
                case 9: return null; // Null command
                default: return "invalid command";
            }
        }

        /// <summary>
        /// Run all stress tests
        /// </summary>
        public StressTestSummary RunAllTests()
        {
            Logger.Log("========== RUNNING ALL STRESS TESTS ==========");
            
            StressTestSummary summary = new StressTestSummary();
            
            try
            {
                summary.SequentialTest = RunSequentialCommandTest(100);
                summary.InvalidInputTest = RunInvalidInputTest(50);
                summary.LargeAssemblyTest = RunLargeAssemblyTest(50);
                summary.FailureInjectionTest = RunFailureInjectionTest(20);
                
                summary.TotalTests = summary.SequentialTest.TotalTests + 
                                    summary.InvalidInputTest.TotalTests + 
                                    summary.LargeAssemblyTest.TotalTests + 
                                    summary.FailureInjectionTest.TotalTests;
                
                summary.TotalSuccess = summary.SequentialTest.SuccessCount + 
                                      summary.InvalidInputTest.SuccessCount + 
                                      summary.LargeAssemblyTest.SuccessCount + 
                                      summary.FailureInjectionTest.SuccessCount;
                
                summary.TotalFailures = summary.SequentialTest.FailureCount + 
                                       summary.InvalidInputTest.FailureCount + 
                                       summary.LargeAssemblyTest.FailureCount + 
                                       summary.FailureInjectionTest.FailureCount;
                
                Logger.LogSuccess($"All stress tests complete: {summary.TotalSuccess}/{summary.TotalTests} passed");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Stress test suite failed: {ex.Message}");
            }
            
            return summary;
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public class StressTestResult
    {
        public int TestNumber { get; set; }
        public string Command { get; set; }
        public string TestType { get; set; }
        public bool Success { get; set; }
        public double Duration { get; set; }
        public string Message { get; set; }
    }

    public class StressTestReport
    {
        public string TestName { get; set; }
        public int TotalTests { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public double TotalDuration { get; set; }
        public double AverageDuration { get; set; }
        public double MinDuration { get; set; }
        public double MaxDuration { get; set; }
        public List<StressTestResult> Results { get; set; }

        public override string ToString()
        {
            return $"{TestName}: {SuccessCount}/{TotalTests} passed in {TotalDuration:F2}s";
        }
    }

    public class StressTestSummary
    {
        public StressTestReport SequentialTest { get; set; }
        public StressTestReport InvalidInputTest { get; set; }
        public StressTestReport LargeAssemblyTest { get; set; }
        public StressTestReport FailureInjectionTest { get; set; }
        public int TotalTests { get; set; }
        public int TotalSuccess { get; set; }
        public int TotalFailures { get; set; }
    }
}
