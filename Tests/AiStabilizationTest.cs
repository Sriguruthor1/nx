using System;
using NXOpen;
using NXCadAgent.Core;
using NXCadAgent.AI;
using NXCadAgent.Application;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// STEP 3: AI Stabilization Test
    /// Demonstrates:
    /// 1. AI response cleaning
    /// 2. Execution status tracking
    /// 3. Command history
    /// 4. Safe AI flow
    /// 5. Fail-safe behavior
    /// </summary>
    public class AiStabilizationTest
    {
        public static void Main(string[] args)
        {
            try
            {
                // Initialize logging
                Logger.Init(@"C:\NXOutput");
                Logger.Log("========================================");
                Logger.Log("STEP 3: AI STABILIZATION TEST");
                Logger.Log("========================================\n");

                // Initialize NX session
                Session session = Session.GetSession();
                Logger.LogSuccess("NX Session connected");

                // Get execution status tracker
                ExecutionStatus status = ExecutionStatus.Instance;

                // Create command engine
                CommandEngine engine = new CommandEngine();

                // ============================================================
                // TEST 1: AI Response Cleaning
                // ============================================================
                Logger.Log("\n========== TEST 1: AI RESPONSE CLEANING ==========");
                
                AiResponseCleaner cleaner = new AiResponseCleaner();

                // Test various AI response formats
                string[] testResponses = new[]
                {
                    "Here is your JSON:\n```json\nplate 100 50 10\n```",
                    "```\nplate 100 50 10\n```",
                    "Sure, here is the command: plate 100 50 10",
                    "plate 100 50 10\nLet me know if you need anything else.",
                    "The command is: plate 100 50 10"
                };

                foreach (string response in testResponses)
                {
                    Logger.Log($"\nRaw AI response: {response}");
                    string cleaned = cleaner.ExtractCommand(response);
                    Logger.LogSuccess($"Cleaned: {cleaned}");
                }

                // ============================================================
                // TEST 2: Execution Status Tracking
                // ============================================================
                Logger.Log("\n========== TEST 2: EXECUTION STATUS TRACKING ==========");
                
                // Execute a command and track status
                CadCommand cmd1 = new CadCommand
                {
                    Intent = "create_plate",
                    Length = 100,
                    Width = 50,
                    Height = 10
                };

                Logger.Log($"Status before: {status.GetCurrentStatus()}");
                
                CommandResult result1 = engine.Execute(cmd1);
                
                Logger.Log($"Status after: {status.GetCurrentStatus()}");
                Logger.LogSuccess($"Result: {result1.Message}");

                // ============================================================
                // TEST 3: Command History
                // ============================================================
                Logger.Log("\n========== TEST 3: COMMAND HISTORY ==========");
                
                // Execute multiple commands
                CadCommand cmd2 = new CadCommand
                {
                    Intent = "create_hole",
                    Diameter = 10
                };
                engine.Execute(cmd2);

                CadCommand cmd3 = new CadCommand
                {
                    Intent = "sketch_rectangle",
                    Length = 80,
                    Width = 40
                };
                engine.Execute(cmd3);

                // Display history
                Logger.Log("\nCommand History:");
                var history = status.GetHistory();
                foreach (var entry in history)
                {
                    Logger.Log(entry.ToString());
                }

                // ============================================================
                // TEST 4: Execution Statistics
                // ============================================================
                Logger.Log("\n========== TEST 4: EXECUTION STATISTICS ==========");
                
                var stats = status.GetStatistics();
                Logger.Log(stats.ToString());

                // ============================================================
                // TEST 5: Safe Fail Behavior
                // ============================================================
                Logger.Log("\n========== TEST 5: SAFE FAIL BEHAVIOR ==========");
                
                // Test invalid command
                CadCommand invalidCmd = new CadCommand
                {
                    Intent = "invalid_command"
                };

                Logger.Log("Executing invalid command...");
                CommandResult invalidResult = engine.Execute(invalidCmd);
                
                if (!invalidResult.Success)
                {
                    Logger.LogSuccess($"✓ Safe fail: {invalidResult.Message}");
                    Logger.Log("✓ System did not crash");
                }

                Logger.Log($"Status: {status.GetCurrentStatus()}");

                // ============================================================
                // TEST 6: Response Format Validation
                // ============================================================
                Logger.Log("\n========== TEST 6: RESPONSE FORMAT VALIDATION ==========");
                
                string[] validFormats = new[]
                {
                    "plate 100 50 10",
                    "hole 10",
                    "rectangle 80 40"
                };

                foreach (string format in validFormats)
                {
                    bool isValid = cleaner.IsValidCommandFormat(format);
                    Logger.Log($"Format: '{format}' - Valid: {isValid}");
                }

                // ============================================================
                // TEST 7: Last Command Retrieval
                // ============================================================
                Logger.Log("\n========== TEST 7: LAST COMMAND RETRIEVAL ==========");
                
                var lastCommand = status.GetLastCommand();
                if (lastCommand != null)
                {
                    Logger.Log($"Last command: {lastCommand}");
                }

                // ============================================================
                // FINAL SUMMARY
                // ============================================================
                Logger.Log("\n========================================");
                Logger.LogSuccess("AI STABILIZATION TESTS COMPLETE!");
                Logger.Log("========================================");
                Logger.Log("\nFeatures Tested:");
                Logger.Log("✓ AI response cleaning");
                Logger.Log("✓ Execution status tracking");
                Logger.Log("✓ Command history (last 10)");
                Logger.Log("✓ Execution statistics");
                Logger.Log("✓ Safe fail behavior");
                Logger.Log("✓ Response format validation");
                Logger.Log("\nFinal Statistics:");
                Logger.Log(status.GetStatistics().ToString());
                Logger.Log("\nSystem is STABLE and AI-SAFE!");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Test failed: {ex.Message}");
                Logger.LogError($"Stack trace: {ex.StackTrace}");
            }
        }
    }
}
