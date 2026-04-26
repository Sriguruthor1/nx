using System;
using NXCadAgent.Application;
using NXCadAgent.Domain;
using NXCadAgent.AI;
using NXCadAgent.Core;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// Test: Advanced CAD Features
    /// Tests cylinder, fillet, chamfer, pattern, and assembly operations
    /// </summary>
    public class AdvancedCADTest
    {
        public static void RunTest()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("ADVANCED CAD FEATURES TEST");
            Console.WriteLine("========================================\n");

            // Test 1: Cylinder
            TestCylinder();

            // Test 2: Fillet
            TestFillet();

            // Test 3: Chamfer
            TestChamfer();

            // Test 4: Pattern
            TestPattern();

            // Test 5: Complete workflow
            TestCompleteWorkflow();

            Console.WriteLine("\n========================================");
            Console.WriteLine("TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        private static void TestCylinder()
        {
            Console.WriteLine("\n--- Test 1: Cylinder ---");

            try
            {
                FeatureBuilderService service = new FeatureBuilderService();
                var result = service.CreateCylinder(20, 100);

                if (result.Success)
                {
                    Console.WriteLine($"✓ Cylinder created: diameter={result.Diameter}mm, height={result.Height}mm");
                }
                else
                {
                    Console.WriteLine("✗ Cylinder creation failed");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }

        private static void TestFillet()
        {
            Console.WriteLine("\n--- Test 2: Fillet ---");

            try
            {
                FeatureBuilderService service = new FeatureBuilderService();
                var fillet = service.CreateFillet(2.0);

                if (fillet != null)
                {
                    Console.WriteLine($"✓ Fillet created: {fillet.Name}");
                }
                else
                {
                    Console.WriteLine("✗ Fillet creation failed");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }

        private static void TestChamfer()
        {
            Console.WriteLine("\n--- Test 3: Chamfer ---");

            try
            {
                FeatureBuilderService service = new FeatureBuilderService();
                var chamfer = service.CreateChamfer(1.5);

                if (chamfer != null)
                {
                    Console.WriteLine($"✓ Chamfer created: {chamfer.Name}");
                }
                else
                {
                    Console.WriteLine("✗ Chamfer creation failed");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }

        private static void TestPattern()
        {
            Console.WriteLine("\n--- Test 4: Pattern ---");

            try
            {
                FeatureBuilderService service = new FeatureBuilderService();
                var pattern = service.PatternFeature(3, 2, 50, 50);

                if (pattern != null)
                {
                    Console.WriteLine($"✓ Pattern created: {pattern.Name}");
                }
                else
                {
                    Console.WriteLine("✗ Pattern creation failed");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }

        private static void TestCompleteWorkflow()
        {
            Console.WriteLine("\n--- Test 5: Complete Workflow ---");

            try
            {
                EnhancedWorkflowEngine engine = new EnhancedWorkflowEngine(useAI: false);

                // Create cylinder with holes and fillet
                string workflow = "cylinder diameter 30 height 100 with 4 holes and fillet";
                Console.WriteLine($"Workflow: \"{workflow}\"");

                WorkflowResult result = engine.ExecuteWorkflow(workflow);

                Console.WriteLine($"\nResult: {(result.Success ? "✓" : "✗")} {result.CompletedSteps}/{result.TotalSteps} steps");

                foreach (WorkflowStep step in result.Steps)
                {
                    Console.WriteLine($"  {step}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Test assembly operations
        /// </summary>
        public static void TestAssembly()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("ASSEMBLY OPERATIONS TEST");
            Console.WriteLine("========================================\n");

            try
            {
                AssemblyService service = new AssemblyService();

                // Create assembly
                Console.WriteLine("Creating assembly...");
                var assemblyResult = service.CreateAssembly("TestAssembly");

                if (assemblyResult.Success)
                {
                    Console.WriteLine($"✓ Assembly created: {assemblyResult.AssemblyName}");
                }
                else
                {
                    Console.WriteLine("✗ Assembly creation failed");
                }

                // Get components
                Console.WriteLine("\nGetting components...");
                var components = service.GetAllComponents();
                Console.WriteLine($"Found {components.Length} components");

            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("ASSEMBLY TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Test engineering model workflow
        /// </summary>
        public static void TestEngineeringModel()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("ENGINEERING MODEL TEST");
            Console.WriteLine("========================================\n");

            EnhancedWorkflowEngine engine = new EnhancedWorkflowEngine(useAI: false);
            ContextManager context = ContextManager.Instance;
            context.ClearContext();

            Console.WriteLine("Creating engineering bracket model...\n");

            // Step 1: Base plate
            Console.WriteLine("Step 1: Create base plate");
            WorkflowResult result1 = engine.ExecuteWorkflow("plate 100x80x10");
            Console.WriteLine($"  {(result1.Success ? "✓" : "✗")} Base plate created\n");

            // Step 2: Mounting holes
            Console.WriteLine("Step 2: Add mounting holes");
            WorkflowResult result2 = engine.ExecuteWorkflow("4 holes diameter 8");
            Console.WriteLine($"  {(result2.Success ? "✓" : "✗")} Mounting holes added\n");

            // Step 3: Edge fillet
            Console.WriteLine("Step 3: Add edge fillet");
            WorkflowResult result3 = engine.ExecuteWorkflow("fillet radius 3");
            Console.WriteLine($"  {(result3.Success ? "✓" : "✗")} Edge fillet added\n");

            // Step 4: Corner chamfer
            Console.WriteLine("Step 4: Add corner chamfer");
            WorkflowResult result4 = engine.ExecuteWorkflow("chamfer distance 2");
            Console.WriteLine($"  {(result4.Success ? "✓" : "✗")} Corner chamfer added\n");

            // Show context summary
            Console.WriteLine("Final Context:");
            Console.WriteLine(context.GetContextSummary());

            Console.WriteLine("\n========================================");
            Console.WriteLine("ENGINEERING MODEL COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Test all advanced features in sequence
        /// </summary>
        public static void TestAllFeatures()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("ALL ADVANCED FEATURES TEST");
            Console.WriteLine("========================================\n");

            CommandExecutor executor = new CommandExecutor();

            // Test cylinder
            Console.WriteLine("1. Testing Cylinder...");
            ParsedCommand cylCmd = new ParsedCommand
            {
                Intent = "create_cylinder",
                Diameter = 25,
                Height = 80,
                IsValid = true
            };
            ExecutionResult cylResult = executor.Execute(cylCmd);
            Console.WriteLine($"   {(cylResult.Success ? "✓" : "✗")} {cylResult.Message ?? cylResult.ErrorMessage}\n");

            // Test fillet
            Console.WriteLine("2. Testing Fillet...");
            ParsedCommand filletCmd = new ParsedCommand
            {
                Intent = "create_fillet",
                Radius = 2.5,
                IsValid = true
            };
            ExecutionResult filletResult = executor.Execute(filletCmd);
            Console.WriteLine($"   {(filletResult.Success ? "✓" : "✗")} {filletResult.Message ?? filletResult.ErrorMessage}\n");

            // Test chamfer
            Console.WriteLine("3. Testing Chamfer...");
            ParsedCommand chamferCmd = new ParsedCommand
            {
                Intent = "create_chamfer",
                Radius = 1.5,
                IsValid = true
            };
            ExecutionResult chamferResult = executor.Execute(chamferCmd);
            Console.WriteLine($"   {(chamferResult.Success ? "✓" : "✗")} {chamferResult.Message ?? chamferResult.ErrorMessage}\n");

            // Test pattern
            Console.WriteLine("4. Testing Pattern...");
            ParsedCommand patternCmd = new ParsedCommand
            {
                Intent = "create_pattern",
                Length = 3,    // countX
                Width = 2,     // countY
                Height = 40,   // spacingX
                Diameter = 30, // spacingY
                IsValid = true
            };
            ExecutionResult patternResult = executor.Execute(patternCmd);
            Console.WriteLine($"   {(patternResult.Success ? "✓" : "✗")} {patternResult.Message ?? patternResult.ErrorMessage}\n");

            Console.WriteLine("========================================");
            Console.WriteLine("ALL FEATURES TEST COMPLETE");
            Console.WriteLine("========================================");
        }
    }
}
