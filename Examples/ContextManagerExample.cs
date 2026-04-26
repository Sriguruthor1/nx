using System;
using NXCadAgent.Application;
using NXCadAgent.AI;
using NXCadAgent.Core;

namespace NXCadAgent.Examples
{
    /// <summary>
    /// Example: Using Enhanced Context Manager
    /// Demonstrates follow-up commands and context reuse
    /// </summary>
    public class ContextManagerExample
    {
        /// <summary>
        /// Example 1: Simple follow-up commands
        /// </summary>
        public static void Example1_SimpleFollowUp()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("EXAMPLE 1: Simple Follow-Up Commands");
            Console.WriteLine("========================================\n");

            ContextManager context = ContextManager.Instance;
            EnhancedWorkflowEngine engine = new EnhancedWorkflowEngine(useAI: false);

            // Command 1: Create plate
            Console.WriteLine("User: \"create plate 100x50x10\"");
            WorkflowResult result1 = engine.ExecuteWorkflow("plate 100x50x10");
            Console.WriteLine($"Result: {(result1.Success ? "✓" : "✗")} {result1.CompletedSteps}/{result1.TotalSteps} steps\n");

            // Command 2: Add holes (uses context from plate)
            Console.WriteLine("User: \"add 4 holes\"");
            
            // Check if we can perform follow-up
            if (context.CanPerformFollowUp("holes"))
            {
                Console.WriteLine("  Context available: Can add holes to existing plate");
                WorkflowResult result2 = engine.ExecuteWorkflow("4 holes diameter 8");
                Console.WriteLine($"Result: {(result2.Success ? "✓" : "✗")} {result2.CompletedSteps}/{result2.TotalSteps} steps\n");
            }
            else
            {
                Console.WriteLine("  ✗ No context available for follow-up\n");
            }

            // Command 3: Add fillet (uses context from previous operations)
            Console.WriteLine("User: \"add fillet\"");
            
            if (context.CanPerformFollowUp("fillet"))
            {
                Console.WriteLine("  Context available: Can add fillet to existing feature");
                WorkflowResult result3 = engine.ExecuteWorkflow("fillet radius 2");
                Console.WriteLine($"Result: {(result3.Success ? "✓" : "✗")} {result3.CompletedSteps}/{result3.TotalSteps} steps\n");
            }

            Console.WriteLine("========================================\n");
        }

        /// <summary>
        /// Example 2: Context validation before execution
        /// </summary>
        public static void Example2_ContextValidation()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("EXAMPLE 2: Context Validation");
            Console.WriteLine("========================================\n");

            ContextManager context = ContextManager.Instance;
            context.ClearContext();

            // Try to add holes without creating plate first
            Console.WriteLine("Attempting to add holes without creating plate...");
            ContextValidationResult validation1 = context.ValidateContext("holes");
            
            Console.WriteLine($"Validation: {validation1.IsValid}");
            if (!validation1.IsValid)
            {
                Console.WriteLine("Warnings:");
                foreach (string warning in validation1.Warnings)
                {
                    Console.WriteLine($"  - {warning}");
                }
                Console.WriteLine("✗ Cannot proceed without context\n");
            }

            // Create plate first
            Console.WriteLine("Creating plate first...");
            context.RecordOperation("create_plate", "plate 100x50x10");
            context.StoreDimensions(new System.Collections.Generic.Dictionary<string, double>
            {
                { "PlateLength", 100 },
                { "PlateWidth", 50 },
                { "PlateHeight", 10 }
            });
            Console.WriteLine("✓ Plate created\n");

            // Now validate again
            Console.WriteLine("Attempting to add holes with context...");
            ContextValidationResult validation2 = context.ValidateContext("holes");
            
            Console.WriteLine($"Validation: {validation2.IsValid}");
            if (validation2.IsValid)
            {
                Console.WriteLine("✓ Context valid, can proceed\n");
            }

            Console.WriteLine("========================================\n");
        }

        /// <summary>
        /// Example 3: Dimension reuse
        /// </summary>
        public static void Example3_DimensionReuse()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("EXAMPLE 3: Dimension Reuse");
            Console.WriteLine("========================================\n");

            ContextManager context = ContextManager.Instance;
            context.ClearContext();

            // Create plate with specific dimensions
            Console.WriteLine("Creating plate 100x50x10...");
            context.StoreDimensions(new System.Collections.Generic.Dictionary<string, double>
            {
                { "PlateLength", 100 },
                { "PlateWidth", 50 },
                { "PlateHeight", 10 }
            });
            context.RecordOperation("create_plate", "plate 100x50x10");
            Console.WriteLine("✓ Plate created\n");

            // Add holes - reuse plate dimensions for positioning
            Console.WriteLine("Adding holes (reusing plate dimensions)...");
            double plateLength = context.GetDimension("PlateLength");
            double plateWidth = context.GetDimension("PlateWidth");
            
            Console.WriteLine($"  Plate dimensions: {plateLength}x{plateWidth}");
            Console.WriteLine($"  Hole positions calculated from plate size");
            
            context.StoreDimension("HoleDiameter", 8);
            context.RecordOperation("create_holes", "add 4 holes");
            Console.WriteLine("✓ Holes added\n");

            // Add fillet - use default or previous radius
            Console.WriteLine("Adding fillet (using default radius)...");
            var inferred = context.InferDimensions("fillet");
            double filletRadius = inferred["Radius"];
            
            Console.WriteLine($"  Inferred fillet radius: {filletRadius}mm");
            context.RecordOperation("create_fillet", "add fillet");
            Console.WriteLine("✓ Fillet added\n");

            Console.WriteLine("========================================\n");
        }

        /// <summary>
        /// Run all examples
        /// </summary>
        public static void RunAllExamples()
        {
            Example1_SimpleFollowUp();
            Example2_ContextValidation();
            Example3_DimensionReuse();

            Console.WriteLine("========================================");
            Console.WriteLine("ALL EXAMPLES COMPLETE");
            Console.WriteLine("========================================");
        }
    }
}
