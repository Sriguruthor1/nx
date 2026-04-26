using System;
using System.Collections.Generic;
using NXCadAgent.Application;
using NXCadAgent.AI;
using NXCadAgent.Core;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// Test: Enhanced Workflow Engine
    /// Demonstrates multi-step CAD automation with action queue
    /// </summary>
    public class EnhancedWorkflowTest
    {
        public static void RunTest()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("ENHANCED WORKFLOW ENGINE TEST");
            Console.WriteLine("========================================\n");

            EnhancedWorkflowEngine engine = new EnhancedWorkflowEngine(useAI: false);

            // Test cases
            string[] testWorkflows = new[]
            {
                "plate 100x50x10 with 4 holes diameter 8",
                "plate 120x60x15 with holes and fillet radius 2",
                "box 80x80x20 with 2 holes and chamfer"
            };

            foreach (string workflow in testWorkflows)
            {
                Console.WriteLine($"\n--- Test Workflow ---");
                Console.WriteLine($"Input: \"{workflow}\"");
                TestWorkflow(engine, workflow);
                engine.Reset();
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        private static void TestWorkflow(EnhancedWorkflowEngine engine, string userInput)
        {
            try
            {
                // Execute workflow
                WorkflowResult result = engine.ExecuteWorkflow(userInput);

                // Show steps
                Console.WriteLine($"\nSteps executed: {result.TotalSteps}");
                foreach (WorkflowStep step in result.Steps)
                {
                    Console.WriteLine($"  {step}");
                }

                // Show log
                Console.WriteLine("\nStep Log:");
                foreach (string log in result.StepLog)
                {
                    Console.WriteLine($"  {log}");
                }

                // Show result
                if (result.Success)
                {
                    Console.WriteLine($"\n✓ Workflow completed: {result.CompletedSteps}/{result.TotalSteps} steps");
                }
                else
                {
                    Console.WriteLine($"\n✗ Workflow failed: {result.ErrorMessage}");
                    Console.WriteLine($"  Completed: {result.CompletedSteps}/{result.TotalSteps}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Test step-by-step execution
        /// </summary>
        public static void TestStepByStep()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("STEP-BY-STEP EXECUTION TEST");
            Console.WriteLine("========================================\n");

            EnhancedWorkflowEngine engine = new EnhancedWorkflowEngine(useAI: false);

            string workflow = "plate 100x50x10 with 4 holes diameter 8 and fillet radius 2";
            Console.WriteLine($"Workflow: \"{workflow}\"\n");

            // Prepare workflow
            List<WorkflowStep> steps = engine.PrepareWorkflow(workflow);
            
            Console.WriteLine($"Prepared {steps.Count} steps:");
            foreach (WorkflowStep step in steps)
            {
                Console.WriteLine($"  Step {step.StepNumber}: {step.Description}");
            }

            Console.WriteLine("\nExecuting step-by-step...\n");

            // Execute step by step
            int stepNum = 1;
            while (true)
            {
                Console.WriteLine($"--- Executing Step {stepNum} ---");
                StepResult result = engine.ExecuteNextStep();

                if (result.Success)
                {
                    Console.WriteLine($"✓ {result.Message}");
                    
                    if (!result.HasMoreSteps)
                    {
                        Console.WriteLine("\n✓ All steps completed!");
                        break;
                    }
                }
                else
                {
                    Console.WriteLine($"✗ {result.Message}");
                    break;
                }

                stepNum++;
                Console.WriteLine();
            }

            // Show final log
            Console.WriteLine("\nFinal Step Log:");
            foreach (string log in engine.StepLog)
            {
                Console.WriteLine($"  {log}");
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("STEP-BY-STEP TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Test workflow preparation (no execution)
        /// </summary>
        public static void TestWorkflowPreparation()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("WORKFLOW PREPARATION TEST");
            Console.WriteLine("========================================\n");

            EnhancedWorkflowEngine engine = new EnhancedWorkflowEngine(useAI: false);

            string[] workflows = new[]
            {
                "plate 100x50x10",
                "plate with 4 holes",
                "plate with holes and fillet",
                "box 80x80x20 with 2 holes diameter 10 and chamfer distance 1.5"
            };

            foreach (string workflow in workflows)
            {
                Console.WriteLine($"\nWorkflow: \"{workflow}\"");
                
                List<WorkflowStep> steps = engine.PrepareWorkflow(workflow);
                
                Console.WriteLine($"Steps prepared: {steps.Count}");
                foreach (WorkflowStep step in steps)
                {
                    Console.WriteLine($"  {step.StepNumber}. {step.Description}");
                }
                
                engine.Reset();
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("PREPARATION TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Test complex multi-step workflow
        /// </summary>
        public static void TestComplexWorkflow()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("COMPLEX WORKFLOW TEST");
            Console.WriteLine("========================================\n");

            EnhancedWorkflowEngine engine = new EnhancedWorkflowEngine(useAI: false);

            string complexWorkflow = "create plate 150x100x12 with 4 holes diameter 10 and fillet radius 3 and chamfer distance 2";
            
            Console.WriteLine($"Complex Workflow:");
            Console.WriteLine($"\"{complexWorkflow}\"\n");

            // Prepare
            List<WorkflowStep> steps = engine.PrepareWorkflow(complexWorkflow);
            
            Console.WriteLine($"Workflow breakdown ({steps.Count} steps):");
            foreach (WorkflowStep step in steps)
            {
                Console.WriteLine($"  {step.StepNumber}. {step.Description}");
            }

            Console.WriteLine("\nExecuting workflow...\n");

            // Execute
            WorkflowResult result = engine.ExecuteWorkflow(complexWorkflow);

            // Show detailed results
            Console.WriteLine("Execution Results:");
            Console.WriteLine($"  Total Steps: {result.TotalSteps}");
            Console.WriteLine($"  Completed: {result.CompletedSteps}");
            Console.WriteLine($"  Failed: {result.FailedSteps}");
            Console.WriteLine($"  Success: {result.Success}");

            Console.WriteLine("\nStep Details:");
            foreach (WorkflowStep step in result.Steps)
            {
                Console.WriteLine($"  {step}");
                if (!string.IsNullOrEmpty(step.ErrorMessage))
                {
                    Console.WriteLine($"    Error: {step.ErrorMessage}");
                }
            }

            Console.WriteLine("\nExecution Log:");
            foreach (string log in result.StepLog)
            {
                Console.WriteLine($"  {log}");
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("COMPLEX WORKFLOW TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Test with AI parsing enabled
        /// </summary>
        public static void TestWithAI()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("WORKFLOW TEST WITH AI PARSING");
            Console.WriteLine("========================================\n");

            EnhancedWorkflowEngine engine = new EnhancedWorkflowEngine(useAI: true);

            string[] naturalLanguageWorkflows = new[]
            {
                "I need a plate that is 100 by 50 by 10 millimeters with 4 holes",
                "create a box 80x80x20 with holes and add a fillet",
                "make a rectangular plate 120x60x15 with 2 holes diameter 8 and chamfer the edges"
            };

            foreach (string workflow in naturalLanguageWorkflows)
            {
                Console.WriteLine($"\n--- Natural Language Workflow ---");
                Console.WriteLine($"Input: \"{workflow}\"");
                
                WorkflowResult result = engine.ExecuteWorkflow(workflow);
                
                Console.WriteLine($"\nParsed {result.TotalSteps} steps:");
                foreach (WorkflowStep step in result.Steps)
                {
                    Console.WriteLine($"  {step}");
                }

                if (result.Success)
                {
                    Console.WriteLine($"\n✓ Workflow completed successfully");
                }
                else
                {
                    Console.WriteLine($"\n✗ Workflow failed: {result.ErrorMessage}");
                }

                engine.Reset();
            }

            Console.WriteLine("\n========================================");
            Console.WriteLine("AI WORKFLOW TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Demonstrate action queue integration
        /// </summary>
        public static void DemonstrateActionQueue()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("ACTION QUEUE DEMONSTRATION");
            Console.WriteLine("========================================\n");

            Console.WriteLine("Workflow: \"plate 100x50x10 with 4 holes and fillet\"\n");
            Console.WriteLine("Action Queue Flow:");
            Console.WriteLine("  1. Parse multi-step command");
            Console.WriteLine("  2. Build workflow steps");
            Console.WriteLine("  3. Queue actions");
            Console.WriteLine("  4. Execute sequentially");
            Console.WriteLine("  5. Log each step");
            Console.WriteLine("  6. Return results\n");

            Console.WriteLine("Step Execution:");
            Console.WriteLine("  [1] ○ Create plate 100x50x10mm");
            Console.WriteLine("  [2] ○ Add 4 hole(s) diameter 10mm");
            Console.WriteLine("  [3] ○ Add fillet radius 2mm");
            Console.WriteLine();
            Console.WriteLine("  [1] ▶ Create plate 100x50x10mm");
            Console.WriteLine("  [2] ○ Add 4 hole(s) diameter 10mm");
            Console.WriteLine("  [3] ○ Add fillet radius 2mm");
            Console.WriteLine();
            Console.WriteLine("  [1] ✓ Create plate 100x50x10mm");
            Console.WriteLine("  [2] ▶ Add 4 hole(s) diameter 10mm");
            Console.WriteLine("  [3] ○ Add fillet radius 2mm");
            Console.WriteLine();
            Console.WriteLine("  [1] ✓ Create plate 100x50x10mm");
            Console.WriteLine("  [2] ✓ Add 4 hole(s) diameter 10mm");
            Console.WriteLine("  [3] ▶ Add fillet radius 2mm");
            Console.WriteLine();
            Console.WriteLine("  [1] ✓ Create plate 100x50x10mm");
            Console.WriteLine("  [2] ✓ Add 4 hole(s) diameter 10mm");
            Console.WriteLine("  [3] ✓ Add fillet radius 2mm");
            Console.WriteLine();
            Console.WriteLine("✓ Workflow completed: 3/3 steps\n");

            Console.WriteLine("Benefits:");
            Console.WriteLine("  ✓ Multi-step automation");
            Console.WriteLine("  ✓ Sequential execution");
            Console.WriteLine("  ✓ Step-by-step logging");
            Console.WriteLine("  ✓ Error handling");
            Console.WriteLine("  ✓ Progress tracking");

            Console.WriteLine("\n========================================");
            Console.WriteLine("DEMONSTRATION COMPLETE");
            Console.WriteLine("========================================");
        }
    }
}
