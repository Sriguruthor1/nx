using System;
using NXCadAgent.AI;
using NXCadAgent.Core;
using NXCadAgent.UI;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// AI and UI Stability Test Suite
    /// Tests: AI response cleaning, JSON validation, status tracking, history, error display
    /// </summary>
    public class AIUIStabilityTest
    {
        public void RunAllTests()
        {
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine("         AI & UI STABILITY TEST SUITE");
            Console.WriteLine("═══════════════════════════════════════════════════════════\n");

            TestAIResponseCleaner();
            TestJSONValidator();
            TestExecutionStatusTracker();
            TestCommandHistory();
            TestErrorDisplay();
            TestFeedbackPanel();
            TestEndToEndStability();

            Console.WriteLine("\n═══════════════════════════════════════════════════════════");
            Console.WriteLine("         ALL TESTS COMPLETED");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
        }

        private void TestAIResponseCleaner()
        {
            Console.WriteLine("TEST: AI Response Cleaner");
            Console.WriteLine("Testing AI output sanitization...\n");

            // Test 1: Clean markdown
            string markdown = "```json\n{\"intent\": \"create_plate\", \"length\": 100}\n```";
            var result1 = AIResponseCleaner.Clean(markdown);
            Console.WriteLine($"  Markdown removal: {(result1.IsValid ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Extract JSON from text
            string embedded = "Here is the JSON: {\"intent\": \"create_hole\", \"diameter\": 10} Hope this helps!";
            var result2 = AIResponseCleaner.Clean(embedded);
            Console.WriteLine($"  JSON extraction: {(result2.IsValid ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Fix common issues
            string broken = "{'intent': 'create_plate', 'length': 100,}";
            var result3 = AIResponseCleaner.Clean(broken);
            Console.WriteLine($"  Fix common issues: {(result3.IsValid ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Handle invalid input
            string invalid = "This is not JSON at all";
            var result4 = AIResponseCleaner.Clean(invalid);
            Console.WriteLine($"  Invalid input handling: {(!result4.IsValid ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ AI Response Cleaner tests completed\n");
        }

        private void TestJSONValidator()
        {
            Console.WriteLine("TEST: JSON Validator");
            Console.WriteLine("Testing JSON validation...\n");

            // Test 1: Valid JSON
            string valid = "{\"intent\": \"create_plate\", \"length\": 100, \"width\": 50, \"height\": 10}";
            var result1 = JSONValidator.Validate(valid);
            Console.WriteLine($"  Valid JSON: {(result1.IsValid ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Missing intent
            string noIntent = "{\"length\": 100, \"width\": 50}";
            var result2 = JSONValidator.Validate(noIntent);
            Console.WriteLine($"  Missing intent detection: {(!result2.IsValid ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Negative dimension
            string negative = "{\"intent\": \"create_plate\", \"length\": -100, \"width\": 50, \"height\": 10}";
            var result3 = JSONValidator.Validate(negative);
            Console.WriteLine($"  Negative dimension detection: {(!result3.IsValid ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: NaN value
            string nan = "{\"intent\": \"create_plate\", \"length\": NaN, \"width\": 50, \"height\": 10}";
            var result4 = JSONValidator.IsValidJSON(nan);
            Console.WriteLine($"  NaN detection: {(!result4 ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Missing required fields
            string incomplete = "{\"intent\": \"create_plate\", \"length\": 100}";
            var result5 = JSONValidator.Validate(incomplete);
            Console.WriteLine($"  Missing fields detection: {(!result5.IsValid ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ JSON Validator tests completed\n");
        }

        private void TestExecutionStatusTracker()
        {
            Console.WriteLine("TEST: Execution Status Tracker");
            Console.WriteLine("Testing real-time status tracking...\n");

            var tracker = ExecutionStatusTracker.Instance;
            tracker.Reset();

            // Test 1: Start operation
            tracker.StartOperation("test_operation", 3);
            var snapshot1 = tracker.GetSnapshot();
            Console.WriteLine($"  Start operation: {(snapshot1.Status == OperationStatus.Running ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Update progress
            tracker.UpdateProgress(1, "Step 1 completed");
            var snapshot2 = tracker.GetSnapshot();
            Console.WriteLine($"  Update progress: {(snapshot2.CompletedSteps == 1 ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Complete operation
            tracker.CompleteOperation("All done");
            var snapshot3 = tracker.GetSnapshot();
            Console.WriteLine($"  Complete operation: {(snapshot3.Status == OperationStatus.Completed ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Fail operation
            tracker.StartOperation("failing_operation");
            tracker.FailOperation("Test error");
            var snapshot4 = tracker.GetSnapshot();
            Console.WriteLine($"  Fail operation: {(snapshot4.Status == OperationStatus.Failed ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Status text
            string statusText = tracker.GetStatusText();
            Console.WriteLine($"  Status text generation: {(!string.IsNullOrEmpty(statusText) ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ Execution Status Tracker tests completed\n");
        }

        private void TestCommandHistory()
        {
            Console.WriteLine("TEST: Command History");
            Console.WriteLine("Testing command tracking...\n");

            var history = CommandHistory.Instance;
            history.Clear();

            // Test 1: Add entry
            history.AddEntry("create plate 100x50x10", "create_plate", true, "Plate created");
            Console.WriteLine($"  Add entry: {(history.GetTotalCount() == 1 ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Add failed entry
            history.AddEntry("invalid command", "unknown", false, null, "Parse error");
            Console.WriteLine($"  Add failed entry: {(history.GetFailureCount() == 1 ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Get recent
            var recent = history.GetRecent(2);
            Console.WriteLine($"  Get recent: {(recent.Count == 2 ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Success rate
            double rate = history.GetSuccessRate();
            Console.WriteLine($"  Success rate calculation: {(rate == 50.0 ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Get last
            var last = history.GetLast();
            Console.WriteLine($"  Get last entry: {(last != null && !last.Success ? "✓ PASS" : "✗ FAIL")}");

            // Test 6: Summary
            string summary = history.GetSummary();
            Console.WriteLine($"  Summary generation: {(!string.IsNullOrEmpty(summary) ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ Command History tests completed\n");
        }

        private void TestErrorDisplay()
        {
            Console.WriteLine("TEST: Error Display");
            Console.WriteLine("Testing user-friendly error formatting...\n");

            // Test 1: Format error
            string error1 = ErrorDisplay.FormatError("Invalid dimension", "create_plate");
            Console.WriteLine($"  Format error: {(!string.IsNullOrEmpty(error1) ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Format success
            string success = ErrorDisplay.FormatSuccess("Operation completed");
            Console.WriteLine($"  Format success: {(success.Contains("✓") ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Format warning
            string warning = ErrorDisplay.FormatWarning("Dimension may be too large");
            Console.WriteLine($"  Format warning: {(warning.Contains("⚠") ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Format progress
            string progress = ErrorDisplay.FormatProgressUpdate(5, 10, "Processing");
            Console.WriteLine($"  Format progress: {(progress.Contains("50%") ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Validation errors
            string[] errors = { "Error 1", "Error 2" };
            string formatted = ErrorDisplay.FormatValidationErrors(errors);
            Console.WriteLine($"  Format validation errors: {(!string.IsNullOrEmpty(formatted) ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ Error Display tests completed\n");
        }

        private void TestFeedbackPanel()
        {
            Console.WriteLine("TEST: Feedback Panel");
            Console.WriteLine("Testing comprehensive UI feedback...\n");

            var panel = new FeedbackPanel();

            // Test 1: Get full feedback
            string full = panel.GetFullFeedback();
            Console.WriteLine($"  Full feedback: {(!string.IsNullOrEmpty(full) ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Get quick status
            string quick = panel.GetQuickStatus();
            Console.WriteLine($"  Quick status: {(!string.IsNullOrEmpty(quick) ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Get history summary
            string historySummary = panel.GetHistorySummary();
            Console.WriteLine($"  History summary: {(!string.IsNullOrEmpty(historySummary) ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Status section
            string statusSection = panel.GetStatusSection();
            Console.WriteLine($"  Status section: {(!string.IsNullOrEmpty(statusSection) ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: History section
            string historySection = panel.GetHistorySection();
            Console.WriteLine($"  History section: {(!string.IsNullOrEmpty(historySection) ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ Feedback Panel tests completed\n");
        }

        private void TestEndToEndStability()
        {
            Console.WriteLine("TEST: End-to-End Stability");
            Console.WriteLine("Testing complete AI-to-UI pipeline...\n");

            try
            {
                // Test 1: Malformed AI response handling
                string malformed = "```json\n{'intent': 'create_plate', 'length': 100,}\n```\nHere you go!";
                var cleaned = AIResponseCleaner.Clean(malformed);
                Console.WriteLine($"  Malformed AI response: {(cleaned.IsValid ? "✓ PASS" : "✗ FAIL")}");

                // Test 2: Invalid JSON rejection
                string invalid = "{invalid json}";
                var validation = JSONValidator.Validate(invalid);
                Console.WriteLine($"  Invalid JSON rejection: {(!validation.IsValid ? "✓ PASS" : "✗ FAIL")}");

                // Test 3: Status tracking during operation
                var tracker = ExecutionStatusTracker.Instance;
                tracker.Reset();
                tracker.StartOperation("stability_test");
                tracker.CompleteOperation();
                Console.WriteLine($"  Status tracking: {(tracker.GetSnapshot().Status == OperationStatus.Completed ? "✓ PASS" : "✗ FAIL")}");

                // Test 4: History persistence
                var history = CommandHistory.Instance;
                int beforeCount = history.GetTotalCount();
                history.AddEntry("test", "test", true, "success");
                int afterCount = history.GetTotalCount();
                Console.WriteLine($"  History persistence: {(afterCount > beforeCount ? "✓ PASS" : "✗ FAIL")}");

                // Test 5: Error display formatting
                string errorMsg = ErrorDisplay.FormatError("Test error", "test_context");
                Console.WriteLine($"  Error formatting: {(errorMsg.Contains("ERROR") ? "✓ PASS" : "✗ FAIL")}");

                Console.WriteLine("✓ End-to-End Stability tests completed\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ End-to-End test failed: {ex.Message}\n");
            }
        }
    }
}
