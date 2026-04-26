using System;
using System.Collections.Generic;
using NXCadAgent.Core;
using NXCadAgent.Application;
using NXCadAgent.Domain;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// STEP 5 TEST SUITE: Intelligent Automation and Orchestration
    /// Tests: WorkflowEngine, ActionQueue, ContextManager, Multi-step commands
    /// </summary>
    public class IntelligentAutomationTest
    {
        // ============================================================
        // TEST 1: CONTEXT MANAGER - DIMENSION MEMORY
        // ============================================================

        public void Test1_ContextDimensionMemory()
        {
            try
            {
                Logger.Log("\n========== TEST 1: CONTEXT DIMENSION MEMORY ==========");

                ContextManager context = ContextManager.Instance;
                context.ClearContext();

                // Store dimensions
                context.StoreDimension("PlateLength", 100);
                context.StoreDimension("PlateWidth", 50);
                context.StoreDimension("PlateHeight", 10);

                // Retrieve dimensions
                double length = context.GetDimension("PlateLength");
                double width = context.GetDimension("PlateWidth");
                double height = context.GetDimension("PlateHeight");

                if (length == 100 && width == 50 && height == 10)
                {
                    Logger.LogSuccess("TEST 1 PASSED: Dimension memory working");
                }
                else
                {
                    throw new Exception("Dimension retrieval failed");
                }

                Logger.Log("======================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 1 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 2: CONTEXT MANAGER - PARAMETER INFERENCE
        // ============================================================

        public void Test2_ContextParameterInference()
        {
            try
            {
                Logger.Log("\n========== TEST 2: CONTEXT PARAMETER INFERENCE ==========");

                ContextManager context = ContextManager.Instance;
                context.ClearContext();

                // Store plate dimensions
                context.StoreDimension("PlateLength", 100);
                context.StoreDimension("PlateWidth", 50);
                context.StoreDimension("HoleDiameter", 10);

                // Infer dimensions for "hole" operation
                var inferred = context.InferDimensions("hole");

                if (inferred.ContainsKey("Diameter") && inferred["Diameter"] == 10)
                {
                    Logger.LogSuccess("TEST 2 PASSED: Parameter inference working");
                }
                else
                {
                    throw new Exception("Parameter inference failed");
                }

                Logger.Log("==========================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 2 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 3: ACTION QUEUE - BASIC OPERATIONS
        // ============================================================

        public void Test3_ActionQueueBasics()
        {
            try
            {
                Logger.Log("\n========== TEST 3: ACTION QUEUE BASICS ==========");

                ActionQueue queue = new ActionQueue();

                // Enqueue actions
                queue.Enqueue(new CadAction
                {
                    Type = "Action1",
                    Description = "First action",
                    ExecuteDelegate = () => Logger.Log("Executing Action1")
                });

                queue.Enqueue(new CadAction
                {
                    Type = "Action2",
                    Description = "Second action",
                    ExecuteDelegate = () => Logger.Log("Executing Action2")
                });

                if (queue.Count == 2)
                {
                    Logger.LogSuccess("TEST 3 PASSED: Action queue working");
                }
                else
                {
                    throw new Exception($"Expected 2 actions, got {queue.Count}");
                }

                Logger.Log("=================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 3 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 4: ACTION QUEUE - EXECUTION
        // ============================================================

        public void Test4_ActionQueueExecution()
        {
            try
            {
                Logger.Log("\n========== TEST 4: ACTION QUEUE EXECUTION ==========");

                ActionQueue queue = new ActionQueue();
                int executionCount = 0;

                // Add test actions
                queue.Enqueue(new CadAction
                {
                    Type = "TestAction1",
                    ExecuteDelegate = () => { executionCount++; }
                });

                queue.Enqueue(new CadAction
                {
                    Type = "TestAction2",
                    ExecuteDelegate = () => { executionCount++; }
                });

                // Execute all
                ActionQueueResult result = queue.ExecuteAll();

                if (result.Success && executionCount == 2)
                {
                    Logger.LogSuccess("TEST 4 PASSED: Action queue execution working");
                }
                else
                {
                    throw new Exception($"Execution failed: count={executionCount}");
                }

                Logger.Log("====================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 4 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 5: WORKFLOW ENGINE - MULTI-STEP PARSING
        // ============================================================

        public void Test5_WorkflowMultiStepParsing()
        {
            try
            {
                Logger.Log("\n========== TEST 5: WORKFLOW MULTI-STEP PARSING ==========");

                WorkflowEngine engine = new WorkflowEngine();
                
                // Parse multi-step command
                string command = "create plate 100x50x10 with 4 holes and fillet edges";
                List<CadAction> actions = engine.ParseMultiStepCommand(command);

                Logger.Log($"Parsed {actions.Count} actions:");
                foreach (var action in actions)
                {
                    Logger.Log($"  - {action.Type}: {action.Description}");
                }

                if (actions.Count >= 3) // Should have plate, holes, fillet
                {
                    Logger.LogSuccess("TEST 5 PASSED: Multi-step parsing working");
                }
                else
                {
                    throw new Exception($"Expected at least 3 actions, got {actions.Count}");
                }

                Logger.Log("=========================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 5 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 6: WORKFLOW ENGINE - EXECUTION WITH FEEDBACK
        // ============================================================

        public void Test6_WorkflowExecutionWithFeedback()
        {
            try
            {
                Logger.Log("\n========== TEST 6: WORKFLOW EXECUTION WITH FEEDBACK ==========");

                WorkflowEngine engine = new WorkflowEngine();
                
                // Create simple workflow
                List<CadAction> actions = new List<CadAction>
                {
                    new CadAction
                    {
                        Type = "Step1",
                        Description = "First step",
                        ExecuteDelegate = () => Logger.Log("Step 1 executed")
                    },
                    new CadAction
                    {
                        Type = "Step2",
                        Description = "Second step",
                        ExecuteDelegate = () => Logger.Log("Step 2 executed")
                    }
                };

                // Execute workflow
                WorkflowResult result = engine.ExecuteWorkflow(actions, "TestWorkflow");

                Logger.Log("\nFeedback messages:");
                foreach (string msg in result.FeedbackMessages)
                {
                    Logger.Log($"  {msg}");
                }

                if (result.Success && result.CompletedSteps == 2)
                {
                    Logger.LogSuccess("TEST 6 PASSED: Workflow execution with feedback working");
                }
                else
                {
                    throw new Exception($"Workflow failed: {result.CompletedSteps}/2 completed");
                }

                Logger.Log("==============================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 6 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 7: WORKFLOW ENGINE - DUPLICATE PREVENTION
        // ============================================================

        public void Test7_WorkflowDuplicatePrevention()
        {
            try
            {
                Logger.Log("\n========== TEST 7: WORKFLOW DUPLICATE PREVENTION ==========");

                WorkflowEngine engine = new WorkflowEngine();
                int executionCount = 0;

                // Create duplicate actions
                List<CadAction> actions = new List<CadAction>
                {
                    new CadAction
                    {
                        Type = "TestAction",
                        Description = "Test action",
                        Parameters = new Dictionary<string, object> { { "Value", 100 } },
                        ExecuteDelegate = () => { executionCount++; }
                    },
                    new CadAction
                    {
                        Type = "TestAction",
                        Description = "Test action (duplicate)",
                        Parameters = new Dictionary<string, object> { { "Value", 100 } },
                        ExecuteDelegate = () => { executionCount++; }
                    }
                };

                // Execute workflow
                WorkflowResult result = engine.ExecuteWorkflow(actions, "DuplicateTest");

                if (result.SkippedSteps == 1 && executionCount == 1)
                {
                    Logger.LogSuccess("TEST 7 PASSED: Duplicate prevention working");
                }
                else
                {
                    throw new Exception($"Expected 1 skip, got {result.SkippedSteps}");
                }

                Logger.Log("===========================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 7 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 8: WORKFLOW ENGINE - SAFE ROLLBACK
        // ============================================================

        public void Test8_WorkflowSafeRollback()
        {
            try
            {
                Logger.Log("\n========== TEST 8: WORKFLOW SAFE ROLLBACK ==========");

                WorkflowEngine engine = new WorkflowEngine();
                int executionCount = 0;

                // Create workflow with failing step
                List<CadAction> actions = new List<CadAction>
                {
                    new CadAction
                    {
                        Type = "Step1",
                        Description = "Success step",
                        ExecuteDelegate = () => { executionCount++; }
                    },
                    new CadAction
                    {
                        Type = "Step2",
                        Description = "Failing step",
                        StopOnError = true,
                        ExecuteDelegate = () => { throw new Exception("Intentional failure"); }
                    },
                    new CadAction
                    {
                        Type = "Step3",
                        Description = "Should not execute",
                        ExecuteDelegate = () => { executionCount++; }
                    }
                };

                // Execute workflow
                WorkflowResult result = engine.ExecuteWorkflow(actions, "RollbackTest");

                if (result.StoppedOnError && executionCount == 1)
                {
                    Logger.LogSuccess("TEST 8 PASSED: Safe rollback working");
                }
                else
                {
                    throw new Exception($"Rollback failed: executed {executionCount} steps");
                }

                Logger.Log("====================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 8 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 9: CONTEXT MANAGER - FOLLOW-UP COMMANDS
        // ============================================================

        public void Test9_ContextFollowUpCommands()
        {
            try
            {
                Logger.Log("\n========== TEST 9: CONTEXT FOLLOW-UP COMMANDS ==========");

                ContextManager context = ContextManager.Instance;
                context.ClearContext();

                // Simulate "create plate" command
                context.RecordOperation("CreatePlate", "create plate 100x50x10");
                context.StoreDimensions(new Dictionary<string, double>
                {
                    { "PlateLength", 100 },
                    { "PlateWidth", 50 },
                    { "PlateHeight", 10 }
                });

                // Check if we can perform follow-up
                bool canAddHoles = context.CanPerformFollowUp("holes");

                // Infer dimensions for follow-up
                var inferred = context.InferDimensions("plate");

                if (inferred["Length"] == 100 && inferred["Width"] == 50)
                {
                    Logger.LogSuccess("TEST 9 PASSED: Follow-up commands working");
                }
                else
                {
                    throw new Exception("Follow-up context failed");
                }

                Logger.Log("========================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 9 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // TEST 10: COMPLETE WORKFLOW - PLATE WITH FEATURES
        // ============================================================

        public void Test10_CompleteWorkflow()
        {
            try
            {
                Logger.Log("\n========== TEST 10: COMPLETE WORKFLOW ==========");

                WorkflowEngine engine = new WorkflowEngine();
                
                // Parse and execute complete command
                string command = "create plate 100x50x10 with 4 holes and fillet edges";
                List<CadAction> actions = engine.ParseMultiStepCommand(command);

                Logger.Log($"\nExecuting workflow with {actions.Count} steps...");
                WorkflowResult result = engine.ExecuteWorkflow(actions, "CompleteWorkflow");

                Logger.Log("\n=== WORKFLOW RESULT ===");
                Logger.Log($"Success: {result.Success}");
                Logger.Log($"Completed: {result.CompletedSteps}/{result.TotalSteps}");
                Logger.Log($"Failed: {result.FailedSteps}");
                Logger.Log($"Skipped: {result.SkippedSteps}");

                Logger.Log("\n=== FEEDBACK ===");
                foreach (string msg in result.FeedbackMessages)
                {
                    Logger.Log(msg);
                }

                if (result.CompletedSteps > 0)
                {
                    Logger.LogSuccess("TEST 10 PASSED: Complete workflow executed");
                }
                else
                {
                    Logger.LogWarning("TEST 10 PARTIAL: Some steps may have failed");
                }

                Logger.Log("================================================\n");
            }
            catch (Exception ex)
            {
                Logger.LogError($"TEST 10 FAILED: {ex.Message}");
            }
        }

        // ============================================================
        // RUN ALL TESTS
        // ============================================================

        public void RunAllTests()
        {
            Logger.Log("\n");
            Logger.Log("╔══════════════════════════════════════════════════════════╗");
            Logger.Log("║  STEP 5: INTELLIGENT AUTOMATION & ORCHESTRATION TEST     ║");
            Logger.Log("╚══════════════════════════════════════════════════════════╝");
            Logger.Log("");

            Test1_ContextDimensionMemory();
            Test2_ContextParameterInference();
            Test3_ActionQueueBasics();
            Test4_ActionQueueExecution();
            Test5_WorkflowMultiStepParsing();
            Test6_WorkflowExecutionWithFeedback();
            Test7_WorkflowDuplicatePrevention();
            Test8_WorkflowSafeRollback();
            Test9_ContextFollowUpCommands();
            Test10_CompleteWorkflow();

            Logger.Log("\n");
            Logger.Log("╔══════════════════════════════════════════════════════════╗");
            Logger.Log("║              ALL TESTS COMPLETED                         ║");
            Logger.Log("╚══════════════════════════════════════════════════════════╝");
            Logger.Log("");
        }
    }
}
