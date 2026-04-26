using System;
using NXCadAgent.AI;
using NXCadAgent.Application;
using NXCadAgent.Core;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// Test: AI Parsing Layer
    /// Demonstrates controlled AI integration:
    /// 1. AI converts text to JSON
    /// 2. Application layer executes
    /// 3. AI never calls NX directly
    /// </summary>
    public class AIParsingLayerTest
    {
        public static void RunTest()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("AI PARSING LAYER TEST");
            Console.WriteLine("========================================\n");

            // Initialize components
            EnhancedAIParser parser = new EnhancedAIParser(useAI: false); // Use fallback for testing
            CommandExecutor executor = new CommandExecutor();

            // Test cases
            string[] testCommands = new[]
            {
                "create plate 100x50x10",
                "make hole diameter 10",
                "draw rectangle 80 by 40",
                "extrude 15"
            };

            foreach (string command in testCommands)
            {
                Console.WriteLine($"\n--- Test: {command} ---");
                TestCommand(parser, executor, command);
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        private static void TestCommand(EnhancedAIParser parser, CommandExecutor executor, string userInput)
        {
            try
            {
                // STEP 1: AI parses text to JSON (AI layer)
                Console.WriteLine($"Input: \"{userInput}\"");
                ParsedCommand parsed = parser.ParseToJson(userInput);

                if (!parsed.IsValid)
                {
                    Console.WriteLine($"❌ Parsing failed: {parsed.ErrorMessage}");
                    return;
                }

                // Show JSON output
                Console.WriteLine($"✓ Parsed JSON:");
                Console.WriteLine(parsed.ToJson());

                // STEP 2: Application layer executes (Execution layer)
                Console.WriteLine("\nExecuting command...");
                ExecutionResult result = executor.Execute(parsed);

                if (result.Success)
                {
                    Console.WriteLine($"✓ {result.Message}");
                }
                else
                {
                    Console.WriteLine($"❌ {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Test with AI enabled (requires API key)
        /// </summary>
        public static void RunTestWithAI()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("AI PARSING LAYER TEST (WITH AI)");
            Console.WriteLine("========================================\n");

            EnhancedAIParser parser = new EnhancedAIParser(useAI: true); // Enable AI
            CommandExecutor executor = new CommandExecutor();

            string[] testCommands = new[]
            {
                "create a plate that is 100 by 50 by 10 millimeters",
                "I need a hole with 10mm diameter",
                "draw me a rectangle 80x40",
                "extrude this by 15mm"
            };

            foreach (string command in testCommands)
            {
                Console.WriteLine($"\n--- Test: {command} ---");
                TestCommand(parser, executor, command);
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Demonstrate JSON output only (no execution)
        /// </summary>
        public static void DemonstrateJsonOutput()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("JSON OUTPUT DEMONSTRATION");
            Console.WriteLine("AI returns ONLY data, no execution");
            Console.WriteLine("========================================\n");

            EnhancedAIParser parser = new EnhancedAIParser(useAI: false);

            string[] examples = new[]
            {
                "create plate 100x50x10",
                "hole diameter 8",
                "rectangle 120x60"
            };

            foreach (string example in examples)
            {
                Console.WriteLine($"Input: \"{example}\"");
                ParsedCommand parsed = parser.ParseToJson(example);
                
                if (parsed.IsValid)
                {
                    Console.WriteLine("Output JSON:");
                    Console.WriteLine(parsed.ToJson());
                    Console.WriteLine();
                }
            }

            Console.WriteLine("========================================");
            Console.WriteLine("Notice: AI only returns structured data");
            Console.WriteLine("Application layer decides what to execute");
            Console.WriteLine("========================================");
        }
    }
}
