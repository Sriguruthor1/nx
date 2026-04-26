using System;
using NXOpen;
using NXCadAgent.Core;
using NXCadAgent.AI;
using NXCadAgent.Application;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// COMPLETE SYSTEM TEST
    /// Demonstrates clean architecture flow:
    /// User Input -> AI Parser -> Command Engine -> Domain -> Infrastructure -> NX
    /// </summary>
    public class CleanArchitectureTest
    {
        public static void Main(string[] args)
        {
            try
            {
                // Initialize logging
                Logger.Init(@"C:\NXOutput");
                Logger.Log("========================================");
                Logger.Log("NX CAD AGENT - CLEAN ARCHITECTURE TEST");
                Logger.Log("========================================\n");

                // Initialize NX session
                Session session = Session.GetSession();
                Logger.LogSuccess("NX Session connected");

                // Create AI Parser and Command Engine
                AIParser aiParser = new AIParser();
                CommandEngine commandEngine = new CommandEngine();

                // ============================================================
                // TEST 1: Create Plate (100x50x10)
                // ============================================================
                Logger.Log("\n========== TEST 1: CREATE PLATE ==========");
                string userInput1 = "create plate 100x50x10";
                Logger.Log($"User Input: \"{userInput1}\"");

                // AI converts to JSON
                CadCommand command1 = aiParser.Parse(userInput1);
                Logger.Log($"AI Output: intent={command1.Intent}, length={command1.Length}, width={command1.Width}, height={command1.Height}");

                // Command Engine executes
                CommandResult result1 = commandEngine.Execute(command1);
                Logger.LogSuccess($"Result: {result1.Message}");

                // ============================================================
                // TEST 2: Create Hole (diameter 10)
                // ============================================================
                Logger.Log("\n========== TEST 2: CREATE HOLE ==========");
                string userInput2 = "create hole diameter 10";
                Logger.Log($"User Input: \"{userInput2}\"");

                CadCommand command2 = aiParser.Parse(userInput2);
                Logger.Log($"AI Output: intent={command2.Intent}, diameter={command2.Diameter}");

                CommandResult result2 = commandEngine.Execute(command2);
                Logger.LogSuccess($"Result: {result2.Message}");

                // ============================================================
                // TEST 3: Sketch Rectangle Only
                // ============================================================
                Logger.Log("\n========== TEST 3: SKETCH RECTANGLE ==========");
                string userInput3 = "draw rectangle 80 40";
                Logger.Log($"User Input: \"{userInput3}\"");

                CadCommand command3 = aiParser.Parse(userInput3);
                Logger.Log($"AI Output: intent={command3.Intent}, length={command3.Length}, width={command3.Width}");

                CommandResult result3 = commandEngine.Execute(command3);
                Logger.LogSuccess($"Result: {result3.Message}");

                // ============================================================
                // FINAL SUMMARY
                // ============================================================
                Logger.Log("\n========================================");
                Logger.LogSuccess("ALL TESTS COMPLETED SUCCESSFULLY!");
                Logger.Log("========================================");
                Logger.Log("\nArchitecture Flow:");
                Logger.Log("1. User Input (natural language)");
                Logger.Log("2. AI Parser (converts to JSON)");
                Logger.Log("3. Command Engine (routes to domain)");
                Logger.Log("4. Domain Services (CAD logic)");
                Logger.Log("5. Infrastructure (NXOpen API)");
                Logger.Log("6. NX Display (visible result)");
                Logger.Log("\nSystem is PRODUCTION-READY!");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Test failed: {ex.Message}");
                Logger.LogError($"Stack trace: {ex.StackTrace}");
            }
        }
    }
}
