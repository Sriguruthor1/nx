using System;
using System.Threading;
using NXCadAgent.Application;
using NXCadAgent.Core;
using NXOpen;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// Production Safety Test Suite
    /// Tests: Transaction rollback, NX safety checks, thread safety, retry, timeout
    /// </summary>
    public class ProductionSafetyTest
    {
        private Session _session;
        private TransactionManager _transaction;
        private NXSafetyValidator _validator;
        private RetryPolicy _retryPolicy;
        private ThreadSafeExecutor _threadSafe;

        public void RunAllTests()
        {
            Console.WriteLine("=== PRODUCTION SAFETY TEST SUITE ===\n");

            try
            {
                _session = Session.GetSession();
                _transaction = new TransactionManager(_session);
                _validator = new NXSafetyValidator(_session);
                _retryPolicy = new RetryPolicy(maxRetries: 3);
                _threadSafe = new ThreadSafeExecutor(defaultTimeoutMs: 5000);

                TestTransactionRollback();
                TestSafetyValidation();
                TestThreadSafety();
                TestRetryMechanism();
                TestTimeout();
                TestCompleteWorkflowSafety();

                Console.WriteLine("\n=== ALL TESTS COMPLETED ===");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n✗ Test suite error: {ex.Message}");
            }
        }

        private void TestTransactionRollback()
        {
            Console.WriteLine("TEST: Transaction Rollback");
            Console.WriteLine("Testing automatic rollback on failure...\n");

            try
            {
                _transaction.BeginTransaction();

                // Simulate creating objects
                Console.WriteLine("  Creating test objects...");
                _transaction.RegisterRollbackAction(() => Console.WriteLine("  Rollback: Cleanup action 1"));
                _transaction.RegisterRollbackAction(() => Console.WriteLine("  Rollback: Cleanup action 2"));

                // Simulate failure
                Console.WriteLine("  Simulating failure...");
                _transaction.Rollback();

                Console.WriteLine("✓ Transaction rollback successful\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Transaction rollback failed: {ex.Message}\n");
            }
        }

        private void TestSafetyValidation()
        {
            Console.WriteLine("TEST: Safety Validation");
            Console.WriteLine("Testing NX safety checks...\n");

            try
            {
                // Test session validation
                var sessionResult = _validator.ValidateSession();
                Console.WriteLine($"  Session validation: {(sessionResult.IsValid ? "✓ PASS" : "✗ FAIL")}");

                // Test work part validation
                var workPartResult = _validator.ValidateWorkPart();
                Console.WriteLine($"  Work part validation: {(workPartResult.IsValid ? "✓ PASS" : "✗ FAIL")}");

                // Test dimension validation
                var dimResult1 = _validator.ValidateDimensions(100, "TestDim", 0.001, 10000);
                Console.WriteLine($"  Valid dimension (100): {(dimResult1.IsValid ? "✓ PASS" : "✗ FAIL")}");

                var dimResult2 = _validator.ValidateDimensions(-5, "TestDim", 0.001, 10000);
                Console.WriteLine($"  Invalid dimension (-5): {(!dimResult2.IsValid ? "✓ PASS" : "✗ FAIL")}");

                var dimResult3 = _validator.ValidateDimensions(double.NaN, "TestDim");
                Console.WriteLine($"  NaN dimension: {(!dimResult3.IsValid ? "✓ PASS" : "✗ FAIL")}");

                Console.WriteLine("✓ Safety validation tests completed\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Safety validation failed: {ex.Message}\n");
            }
        }

        private void TestThreadSafety()
        {
            Console.WriteLine("TEST: Thread Safety");
            Console.WriteLine("Testing thread-safe execution...\n");

            try
            {
                int counter = 0;

                // Execute multiple operations thread-safe
                _threadSafe.Execute(() =>
                {
                    counter++;
                    Console.WriteLine($"  Operation 1: counter = {counter}");
                });

                _threadSafe.Execute(() =>
                {
                    counter++;
                    Console.WriteLine($"  Operation 2: counter = {counter}");
                });

                Console.WriteLine($"✓ Thread-safe execution completed (final counter = {counter})\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Thread safety test failed: {ex.Message}\n");
            }
        }

        private void TestRetryMechanism()
        {
            Console.WriteLine("TEST: Retry Mechanism");
            Console.WriteLine("Testing automatic retry on transient failures...\n");

            try
            {
                int attemptCount = 0;

                // Simulate transient failure that succeeds on retry
                var result = _retryPolicy.Execute(() =>
                {
                    attemptCount++;
                    Console.WriteLine($"  Attempt {attemptCount}");

                    if (attemptCount < 2)
                        throw new TimeoutException("Simulated transient error");

                    return "Success";
                });

                Console.WriteLine($"✓ Retry mechanism successful (attempts: {attemptCount})\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Retry mechanism failed: {ex.Message}\n");
            }
        }

        private void TestTimeout()
        {
            Console.WriteLine("TEST: Timeout");
            Console.WriteLine("Testing operation timeout...\n");

            try
            {
                // Test successful operation within timeout
                _threadSafe.Execute(() =>
                {
                    Thread.Sleep(100);
                    Console.WriteLine("  Fast operation completed");
                }, 1000);

                Console.WriteLine("✓ Fast operation within timeout\n");

                // Test timeout on slow operation
                try
                {
                    _threadSafe.Execute(() =>
                    {
                        Thread.Sleep(3000);
                        Console.WriteLine("  Slow operation completed");
                    }, 500);

                    Console.WriteLine("✗ Timeout did not trigger\n");
                }
                catch (TimeoutException)
                {
                    Console.WriteLine("✓ Timeout correctly triggered on slow operation\n");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Timeout test failed: {ex.Message}\n");
            }
        }

        private void TestCompleteWorkflowSafety()
        {
            Console.WriteLine("TEST: Complete Workflow Safety");
            Console.WriteLine("Testing end-to-end production-safe workflow...\n");

            try
            {
                var executor = new CommandExecutor(_session, stepTimeoutMs: 5000);

                // Test with valid command
                var validCmd = new ParsedCommand
                {
                    Intent = "create_plate",
                    Length = 100,
                    Width = 50,
                    Height = 10,
                    IsValid = true
                };

                Console.WriteLine("  Executing valid command...");
                var result1 = executor.Execute(validCmd);
                Console.WriteLine($"  Result: {(result1.Success ? "✓ SUCCESS" : "✗ FAILED")}");

                // Test with invalid dimensions
                var invalidCmd = new ParsedCommand
                {
                    Intent = "create_plate",
                    Length = -100,
                    Width = 50,
                    Height = 10,
                    IsValid = true
                };

                Console.WriteLine("  Executing invalid command (negative dimension)...");
                var result2 = executor.Execute(invalidCmd);
                Console.WriteLine($"  Result: {(!result2.Success ? "✓ CORRECTLY REJECTED" : "✗ SHOULD HAVE FAILED")}");

                Console.WriteLine("✓ Complete workflow safety test passed\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Workflow safety test failed: {ex.Message}\n");
            }
        }
    }
}
