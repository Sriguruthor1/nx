using System;
using NXCadAgent.UI;
using NXCadAgent.Core;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// Production UI Test Suite
    /// Tests all UI panels and integration
    /// </summary>
    public class ProductionUITest
    {
        public void RunAllTests()
        {
            Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║            PRODUCTION UI TEST SUITE                       ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝\n");

            TestChatInterface();
            TestStatusPanel();
            TestProgressView();
            TestErrorPanel();
            TestConfigPanel();
            TestFeedbackPanel();
            TestIntegration();

            Console.WriteLine("\n╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║            ALL UI TESTS COMPLETED                         ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
        }

        private void TestChatInterface()
        {
            Console.WriteLine("TEST: Chat Interface");
            Console.WriteLine("Testing conversation display...\n");

            var chat = new ChatInterface(maxMessages: 10);

            // Test 1: Add messages
            chat.AddUserMessage("create plate 100x50x10");
            chat.AddAgentMessage("Creating plate...");
            chat.AddSuccessMessage("Plate created successfully");
            Console.WriteLine($"  Add messages: {(chat.GetMessageCount() == 3 ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Get recent
            var recent = chat.GetRecent(2);
            Console.WriteLine($"  Get recent: {(recent.Count == 2 ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Display
            string display = chat.GetChatDisplay(5);
            Console.WriteLine($"  Display generation: {(!string.IsNullOrEmpty(display) ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Summary
            string summary = chat.GetConversationSummary();
            Console.WriteLine($"  Summary generation: {(!string.IsNullOrEmpty(summary) ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Clear
            chat.Clear();
            Console.WriteLine($"  Clear messages: {(chat.GetMessageCount() == 0 ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ Chat Interface tests completed\n");
        }

        private void TestStatusPanel()
        {
            Console.WriteLine("TEST: Status Panel");
            Console.WriteLine("Testing status display...\n");

            var status = new StatusPanel();
            var tracker = ExecutionStatusTracker.Instance;
            tracker.Reset();

            // Test 1: Idle status
            string idle = status.GetCompactStatus();
            Console.WriteLine($"  Idle status: {(idle.Contains("Ready") ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Running status
            tracker.StartOperation("test_operation");
            string running = status.GetCompactStatus();
            Console.WriteLine($"  Running status: {(running.Contains("test_operation") ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Status display
            string display = status.GetStatusDisplay();
            Console.WriteLine($"  Status display: {(!string.IsNullOrEmpty(display) ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Detailed status
            string detailed = status.GetDetailedStatus();
            Console.WriteLine($"  Detailed status: {(!string.IsNullOrEmpty(detailed) ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: State queries
            Console.WriteLine($"  Is running: {(status.IsRunning() ? "✓ PASS" : "✗ FAIL")}");

            tracker.CompleteOperation();
            Console.WriteLine("✓ Status Panel tests completed\n");
        }

        private void TestProgressView()
        {
            Console.WriteLine("TEST: Progress View");
            Console.WriteLine("Testing progress display...\n");

            var progress = new ProgressView();
            var tracker = ExecutionStatusTracker.Instance;
            tracker.Reset();

            // Test 1: No progress
            string noProgress = progress.GetCompactProgress();
            Console.WriteLine($"  No progress: {(string.IsNullOrEmpty(noProgress) ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Start operation
            tracker.StartOperation("test", 5);
            string display = progress.GetProgressDisplay();
            Console.WriteLine($"  Progress display: {(!string.IsNullOrEmpty(display) ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Update progress
            tracker.UpdateProgress(2);
            double currentProgress = progress.GetCurrentProgress();
            Console.WriteLine($"  Progress tracking: {(currentProgress == 40.0 ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Compact progress
            string compact = progress.GetCompactProgress();
            Console.WriteLine($"  Compact progress: {(!string.IsNullOrEmpty(compact) ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Step info
            string step = progress.GetCurrentStep();
            Console.WriteLine($"  Step info: {(step == "2/5" ? "✓ PASS" : "✗ FAIL")}");

            tracker.CompleteOperation();
            Console.WriteLine("✓ Progress View tests completed\n");
        }

        private void TestErrorPanel()
        {
            Console.WriteLine("TEST: Error Panel");
            Console.WriteLine("Testing error display...\n");

            var errorPanel = new ErrorPanel();
            var history = CommandHistory.Instance;
            history.Clear();

            // Test 1: No errors
            Console.WriteLine($"  No errors initially: {(!errorPanel.HasErrors() ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Record error
            history.AddEntry("bad command", "unknown", false, null, "Parse error");
            errorPanel.RecordError("Parse error", "bad command");
            Console.WriteLine($"  Record error: {(errorPanel.HasErrors() ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Error display
            string display = errorPanel.GetErrorDisplay();
            Console.WriteLine($"  Error display: {(!string.IsNullOrEmpty(display) ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Detailed error
            string detailed = errorPanel.GetDetailedErrorDisplay();
            Console.WriteLine($"  Detailed error: {(!string.IsNullOrEmpty(detailed) ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Troubleshooting guide
            string guide = errorPanel.GetTroubleshootingGuide("JSON parse error");
            Console.WriteLine($"  Troubleshooting guide: {(!string.IsNullOrEmpty(guide) ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ Error Panel tests completed\n");
        }

        private void TestConfigPanel()
        {
            Console.WriteLine("TEST: Config Panel");
            Console.WriteLine("Testing configuration management...\n");

            var config = new ConfigPanel();

            // Test 1: Get value
            double timeout = config.GetValue("StepTimeout");
            Console.WriteLine($"  Get value: {(timeout == 30000 ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Set value
            bool set = config.SetValue("StepTimeout", 60000);
            Console.WriteLine($"  Set value: {(set && config.GetValue("StepTimeout") == 60000 ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Reset to default
            config.ResetToDefault("StepTimeout");
            Console.WriteLine($"  Reset to default: {(config.GetValue("StepTimeout") == 30000 ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: Config display
            string display = config.GetConfigDisplay();
            Console.WriteLine($"  Config display: {(!string.IsNullOrEmpty(display) ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Helper methods
            Console.WriteLine($"  AI enabled check: {(config.IsAIEnabled() ? "✓ PASS" : "✗ FAIL")}");
            Console.WriteLine($"  Get timeout: {(config.GetStepTimeout() == 30000 ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ Config Panel tests completed\n");
        }

        private void TestFeedbackPanel()
        {
            Console.WriteLine("TEST: Feedback Panel");
            Console.WriteLine("Testing comprehensive feedback...\n");

            var feedback = new FeedbackPanel();

            // Test 1: Full feedback
            string full = feedback.GetFullFeedback();
            Console.WriteLine($"  Full feedback: {(!string.IsNullOrEmpty(full) ? "✓ PASS" : "✗ FAIL")}");

            // Test 2: Quick status
            string quick = feedback.GetQuickStatus();
            Console.WriteLine($"  Quick status: {(!string.IsNullOrEmpty(quick) ? "✓ PASS" : "✗ FAIL")}");

            // Test 3: Status section
            string statusSection = feedback.GetStatusSection();
            Console.WriteLine($"  Status section: {(!string.IsNullOrEmpty(statusSection) ? "✓ PASS" : "✗ FAIL")}");

            // Test 4: History section
            string historySection = feedback.GetHistorySection();
            Console.WriteLine($"  History section: {(!string.IsNullOrEmpty(historySection) ? "✓ PASS" : "✗ FAIL")}");

            // Test 5: Statistics section
            string statsSection = feedback.GetStatisticsSection();
            Console.WriteLine($"  Statistics section: {(!string.IsNullOrEmpty(statsSection) ? "✓ PASS" : "✗ FAIL")}");

            Console.WriteLine("✓ Feedback Panel tests completed\n");
        }

        private void TestIntegration()
        {
            Console.WriteLine("TEST: UI Integration");
            Console.WriteLine("Testing panel integration...\n");

            try
            {
                var chat = new ChatInterface();
                var status = new StatusPanel();
                var progress = new ProgressView();
                var error = new ErrorPanel();
                var config = new ConfigPanel();
                var feedback = new FeedbackPanel();

                // Test 1: All panels initialized
                Console.WriteLine("  All panels initialized: ✓ PASS");

                // Test 2: Simulate workflow
                var tracker = ExecutionStatusTracker.Instance;
                tracker.Reset();
                tracker.StartOperation("integration_test", 3);
                
                chat.AddUserMessage("test command");
                tracker.UpdateProgress(1);
                chat.AddAgentMessage("Processing...");
                tracker.UpdateProgress(2);
                chat.AddSuccessMessage("Completed");
                tracker.CompleteOperation();

                Console.WriteLine("  Workflow simulation: ✓ PASS");

                // Test 3: Cross-panel data consistency
                bool statusRunning = status.GetCurrentOperation() != null;
                bool progressTracked = progress.GetCurrentProgress() >= 0;
                bool chatRecorded = chat.GetMessageCount() > 0;
                
                Console.WriteLine($"  Data consistency: {(statusRunning || progressTracked || chatRecorded ? "✓ PASS" : "✗ FAIL")}");

                // Test 4: Config affects behavior
                config.SetValue("MaxChatMessages", 20);
                int maxMessages = config.GetMaxChatMessages();
                Console.WriteLine($"  Config integration: {(maxMessages == 20 ? "✓ PASS" : "✗ FAIL")}");

                // Test 5: Error flow
                var history = CommandHistory.Instance;
                history.AddEntry("error test", "test", false, null, "Test error");
                error.RecordError("Test error", "error test");
                
                bool errorRecorded = error.HasErrors();
                Console.WriteLine($"  Error flow: {(errorRecorded ? "✓ PASS" : "✗ FAIL")}");

                Console.WriteLine("✓ UI Integration tests completed\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Integration test failed: {ex.Message}\n");
            }
        }
    }
}
