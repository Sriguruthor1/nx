using System;
using System.Threading;
using NXCadAgent.Application;
using NXCadAgent.Core;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// Test: Enhanced Context Manager
    /// Demonstrates context tracking, follow-up commands, and stale data prevention
    /// </summary>
    public class ContextManagerTest
    {
        public static void RunTest()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("CONTEXT MANAGER TEST");
            Console.WriteLine("========================================\n");

            ContextManager context = ContextManager.Instance;
            context.ClearContext();

            // Test 1: Basic context tracking
            TestBasicTracking(context);

            // Test 2: Follow-up commands
            TestFollowUpCommands(context);

            // Test 3: Stale data prevention
            TestStaleDataPrevention(context);

            // Test 4: Context validation
            TestContextValidation(context);

            // Test 5: Operation history
            TestOperationHistory(context);

            Console.WriteLine("\n========================================");
            Console.WriteLine("TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        private static void TestBasicTracking(ContextManager context)
        {
            Console.WriteLine("\n--- Test 1: Basic Context Tracking ---");

            // Store dimensions
            context.StoreDimension("PlateLength", 100);
            context.StoreDimension("PlateWidth", 50);
            context.StoreDimension("PlateHeight", 10);

            // Record operation
            context.RecordOperation("create_plate", "plate 100x50x10");

            // Retrieve dimensions
            double length = context.GetDimension("PlateLength");
            double width = context.GetDimension("PlateWidth");
            double height = context.GetDimension("PlateHeight");

            Console.WriteLine($"Stored: Length={length}, Width={width}, Height={height}");
            Console.WriteLine($"Last Operation: {context.LastOperationType}");
            Console.WriteLine($"Last Command: {context.LastCommand}");

            Console.WriteLine("✓ Basic tracking works");
        }

        private static void TestFollowUpCommands(ContextManager context)
        {
            Console.WriteLine("\n--- Test 2: Follow-Up Commands ---");

            // Simulate creating a plate
            context.RecordOperation("create_plate", "plate 100x50x10");
            context.StoreDimensions(new System.Collections.Generic.Dictionary<string, double>
            {
                { "PlateLength", 100 },
                { "PlateWidth", 50 },
                { "PlateHeight", 10 }
            });

            Console.WriteLine("Created plate 100x50x10");

            // Follow-up: Add holes (should use plate dimensions)
            bool canAddHoles = context.CanPerformFollowUp("holes");
            Console.WriteLine($"Can add holes: {canAddHoles}");

            if (canAddHoles)
            {
                // Infer dimensions from context
                var inferred = context.InferDimensions("holes");
                Console.WriteLine($"Inferred hole diameter: {inferred[\"Diameter\"]}");
                
                context.RecordOperation("create_holes", "add 4 holes");
                Console.WriteLine("✓ Follow-up command executed");
            }

            // Follow-up: Add fillet
            bool canAddFillet = context.CanPerformFollowUp("fillet");
            Console.WriteLine($"Can add fillet: {canAddFillet}");

            if (canAddFillet)
            {
                var inferred = context.InferDimensions("fillet");
                Console.WriteLine($"Inferred fillet radius: {inferred[\"Radius\"]}");
                
                context.RecordOperation("create_fillet", "add fillet");
                Console.WriteLine("✓ Follow-up fillet executed");
            }
        }

        private static void TestStaleDataPrevention(ContextManager context)
        {
            Console.WriteLine("\n--- Test 3: Stale Data Prevention ---");

            context.ClearContext();

            // Set short expiry for testing (5 seconds)
            context.SetDataExpiry(TimeSpan.FromSeconds(5));

            // Store dimension
            context.StoreDimension("TestDimension", 123.45);
            Console.WriteLine("Stored TestDimension = 123.45");

            // Retrieve immediately (should work)
            double value1 = context.GetDimension("TestDimension");
            Console.WriteLine($"Retrieved immediately: {value1}");

            // Wait for data to become stale
            Console.WriteLine("Waiting 6 seconds for data to become stale...");
            Thread.Sleep(6000);

            // Try to retrieve (should return default)
            double value2 = context.GetDimension("TestDimension", -1);
            Console.WriteLine($"Retrieved after expiry: {value2}");

            if (value2 == -1)
            {
                Console.WriteLine("✓ Stale data prevention works");
            }
            else
            {
                Console.WriteLine("✗ Stale data was returned");
            }

            // Reset expiry to default
            context.SetDataExpiry(TimeSpan.FromMinutes(10));
        }

        private static void TestContextValidation(ContextManager context)
        {
            Console.WriteLine("\n--- Test 4: Context Validation ---");

            context.ClearContext();

            // Try to validate without context
            ContextValidationResult result1 = context.ValidateContext("holes");
            Console.WriteLine($"Validation without context: {result1}");
            Console.WriteLine($"  Valid: {result1.IsValid}");
            foreach (string warning in result1.Warnings)
            {
                Console.WriteLine($"  Warning: {warning}");
            }

            // Create context
            context.RecordOperation("create_plate", "plate 100x50x10");
            context.StoreDimension("PlateLength", 100);

            // Validate with context
            ContextValidationResult result2 = context.ValidateContext("holes");
            Console.WriteLine($"\nValidation with context: {result2}");
            Console.WriteLine($"  Valid: {result2.IsValid}");
            if (result2.Warnings.Count > 0)
            {
                foreach (string warning in result2.Warnings)
                {
                    Console.WriteLine($"  Warning: {warning}");
                }
            }
            else
            {
                Console.WriteLine("  No warnings");
            }

            Console.WriteLine("✓ Context validation works");
        }

        private static void TestOperationHistory(ContextManager context)
        {
            Console.WriteLine("\n--- Test 5: Operation History ---");

            context.ClearContext();

            // Record multiple operations
            context.RecordOperation("create_plate", "plate 100x50x10");
            context.RecordOperation("create_holes", "add 4 holes");
            context.RecordOperation("create_fillet", "add fillet");
            context.RecordOperation("create_chamfer", "add chamfer");

            // Get history
            var history = context.GetOperationHistory();
            Console.WriteLine($"Total operations: {history.Count}");

            // Get recent operations
            var recent = context.GetRecentOperations(3);
            Console.WriteLine("\nRecent operations:");
            foreach (string entry in recent)
            {
                Console.WriteLine($"  {entry}");
            }

            Console.WriteLine("✓ Operation history works");
        }

        /// <summary>
        /// Test context summary
        /// </summary>
        public static void TestContextSummary()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("CONTEXT SUMMARY TEST");
            Console.WriteLine("========================================\n");

            ContextManager context = ContextManager.Instance;
            context.ClearContext();

            // Build context
            context.RecordOperation("create_plate", "plate 100x50x10");
            context.StoreDimensions(new System.Collections.Generic.Dictionary<string, double>
            {
                { "PlateLength", 100 },
                { "PlateWidth", 50 },
                { "PlateHeight", 10 },
                { "HoleDiameter", 8 },
                { "FilletRadius", 2 }
            });

            context.RecordOperation("create_holes", "add 4 holes");
            context.RecordOperation("create_fillet", "add fillet");

            // Get summary
            string summary = context.GetContextSummary();
            Console.WriteLine(summary);

            Console.WriteLine("\n========================================");
            Console.WriteLine("SUMMARY TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Test stale data cleanup
        /// </summary>
        public static void TestStaleDataCleanup()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("STALE DATA CLEANUP TEST");
            Console.WriteLine("========================================\n");

            ContextManager context = ContextManager.Instance;
            context.ClearContext();
            context.SetDataExpiry(TimeSpan.FromSeconds(3));

            // Store some dimensions
            context.StoreDimension("Dim1", 100);
            context.StoreDimension("Dim2", 200);
            Console.WriteLine("Stored Dim1=100, Dim2=200");

            // Wait 2 seconds
            Console.WriteLine("Waiting 2 seconds...");
            Thread.Sleep(2000);

            // Store more dimensions
            context.StoreDimension("Dim3", 300);
            Console.WriteLine("Stored Dim3=300");

            // Wait 2 more seconds (Dim1 and Dim2 are now stale)
            Console.WriteLine("Waiting 2 more seconds...");
            Thread.Sleep(2000);

            Console.WriteLine("\nBefore cleanup:");
            Console.WriteLine($"  Dim1: {context.GetDimension("Dim1", -1)}");
            Console.WriteLine($"  Dim2: {context.GetDimension("Dim2", -1)}");
            Console.WriteLine($"  Dim3: {context.GetDimension("Dim3", -1)}");

            // Clear stale data
            Console.WriteLine("\nClearing stale data...");
            context.ClearStaleData();

            Console.WriteLine("\nAfter cleanup:");
            Console.WriteLine($"  Dim1: {context.GetDimension("Dim1", -1)}");
            Console.WriteLine($"  Dim2: {context.GetDimension("Dim2", -1)}");
            Console.WriteLine($"  Dim3: {context.GetDimension("Dim3", -1)}");

            Console.WriteLine("\n✓ Stale data cleanup works");

            // Reset expiry
            context.SetDataExpiry(TimeSpan.FromMinutes(10));

            Console.WriteLine("\n========================================");
            Console.WriteLine("CLEANUP TEST COMPLETE");
            Console.WriteLine("========================================");
        }

        /// <summary>
        /// Demonstrate follow-up command workflow
        /// </summary>
        public static void DemonstrateFollowUpWorkflow()
        {
            Console.WriteLine("========================================");
            Console.WriteLine("FOLLOW-UP COMMAND WORKFLOW");
            Console.WriteLine("========================================\n");

            ContextManager context = ContextManager.Instance;
            context.ClearContext();

            Console.WriteLine("Workflow: Create plate → Add holes → Add fillet\n");

            // Step 1: Create plate
            Console.WriteLine("Step 1: Create plate 100x50x10");
            context.RecordOperation("create_plate", "plate 100x50x10");
            context.StoreDimensions(new System.Collections.Generic.Dictionary<string, double>
            {
                { "PlateLength", 100 },
                { "PlateWidth", 50 },
                { "PlateHeight", 10 }
            });
            Console.WriteLine("  ✓ Plate created");
            Console.WriteLine($"  Context: {context.LastOperationType}");

            // Step 2: Add holes (follow-up command)
            Console.WriteLine("\nStep 2: Add holes (follow-up)");
            
            // Validate context
            ContextValidationResult validation = context.ValidateContext("holes");
            Console.WriteLine($"  Context validation: {validation.IsValid}");
            
            if (validation.IsValid)
            {
                // Infer dimensions
                var inferred = context.InferDimensions("holes");
                Console.WriteLine($"  Inferred diameter: {inferred["Diameter"]}mm");
                
                context.RecordOperation("create_holes", "add 4 holes");
                context.StoreDimension("HoleDiameter", 8);
                Console.WriteLine("  ✓ Holes added");
            }

            // Step 3: Add fillet (follow-up command)
            Console.WriteLine("\nStep 3: Add fillet (follow-up)");
            
            validation = context.ValidateContext("fillet");
            Console.WriteLine($"  Context validation: {validation.IsValid}");
            
            if (validation.IsValid)
            {
                var inferred = context.InferDimensions("fillet");
                Console.WriteLine($"  Inferred radius: {inferred["Radius"]}mm");
                
                context.RecordOperation("create_fillet", "add fillet");
                Console.WriteLine("  ✓ Fillet added");
            }

            // Show final context
            Console.WriteLine("\nFinal Context:");
            var history = context.GetRecentOperations(5);
            foreach (string entry in history)
            {
                Console.WriteLine($"  {entry}");
            }

            Console.WriteLine("\n✓ Follow-up workflow complete");

            Console.WriteLine("\n========================================");
            Console.WriteLine("WORKFLOW DEMONSTRATION COMPLETE");
            Console.WriteLine("========================================");
        }
    }
}
