using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;
using NXCadAgent.Domain;

namespace NXCadAgent.Application
{
    /// <summary>
    /// Application Service: Execution Pipeline
    /// Handles multi-step command execution with safe ordering
    /// Ensures: Sketch → Extrude → Features → Assembly
    /// </summary>
    public class ExecutionPipeline
    {
        private readonly CADStateManager _state;
        private readonly List<string> _executionLog;

        public ExecutionPipeline()
        {
            _state = CADStateManager.Instance;
            _executionLog = new List<string>();
        }

        public List<string> ExecutionLog => _executionLog;

        // ============================================================
        // PIPELINE EXECUTION
        // ============================================================

        /// <summary>
        /// Execute multi-step command pipeline
        /// Example: "create plate with 4 holes and fillet edges"
        /// </summary>
        public PipelineResult ExecutePipeline(PipelineCommand command)
        {
            try
            {
                Logger.Log("========== EXECUTION PIPELINE ==========");
                Logger.Log(string.Format("Command: {0}", command.Description));
                _executionLog.Clear();

                PipelineResult result = new PipelineResult
                {
                    Success = true,
                    CommandDescription = command.Description
                };

                // Phase 1: Sketch operations
                if (command.SketchSteps.Count > 0)
                {
                    Logger.Log("\n[PHASE 1: SKETCH]");
                    LogStep("Starting sketch phase");
                    
                    foreach (var step in command.SketchSteps)
                    {
                        ExecuteStep(step);
                    }
                    
                    LogStep("Sketch phase completed");
                }

                // Phase 2: Extrude operations
                if (command.ExtrudeSteps.Count > 0)
                {
                    Logger.Log("\n[PHASE 2: EXTRUDE]");
                    LogStep("Starting extrude phase");
                    
                    foreach (var step in command.ExtrudeSteps)
                    {
                        ExecuteStep(step);
                    }
                    
                    LogStep("Extrude phase completed");
                }

                // Phase 3: Feature operations (holes, fillets, chamfers, patterns)
                if (command.FeatureSteps.Count > 0)
                {
                    Logger.Log("\n[PHASE 3: FEATURES]");
                    LogStep("Starting features phase");
                    
                    foreach (var step in command.FeatureSteps)
                    {
                        ExecuteStep(step);
                    }
                    
                    LogStep("Features phase completed");
                }

                // Phase 4: Assembly operations
                if (command.AssemblySteps.Count > 0)
                {
                    Logger.Log("\n[PHASE 4: ASSEMBLY]");
                    LogStep("Starting assembly phase");
                    
                    foreach (var step in command.AssemblySteps)
                    {
                        ExecuteStep(step);
                    }
                    
                    LogStep("Assembly phase completed");
                }

                result.ExecutionLog = new List<string>(_executionLog);
                
                Logger.LogSuccess("Pipeline execution completed");
                Logger.Log("========================================\n");

                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("ExecutePipeline failed: {0}", ex.Message));
                LogStep(string.Format("ERROR: {0}", ex.Message));
                
                return new PipelineResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    ExecutionLog = new List<string>(_executionLog)
                };
            }
        }

        // ============================================================
        // STEP EXECUTION
        // ============================================================

        private void ExecuteStep(PipelineStep step)
        {
            try
            {
                Logger.Log(string.Format("  → {0}", step.Description));
                LogStep(step.Description);

                if (step.Action != null)
                {
                    step.Action.Invoke();
                    LogStep(string.Format("  ✓ {0} completed", step.Description));
                }
            }
            catch (Exception ex)
            {
                string error = string.Format("  ✗ {0} failed: {1}", step.Description, ex.Message);
                Logger.LogError(error);
                LogStep(error);
                throw;
            }
        }

        private void LogStep(string message)
        {
            _executionLog.Add(string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, message));
        }

        // ============================================================
        // PIPELINE BUILDER
        // ============================================================

        /// <summary>
        /// Create pipeline command from natural language
        /// Example: "create plate with 4 holes and fillet edges"
        /// </summary>
        public PipelineCommand BuildPipelineFromDescription(string description)
        {
            try
            {
                Logger.Log(string.Format("Building pipeline from: {0}", description));

                PipelineCommand command = new PipelineCommand
                {
                    Description = description
                };

                string lower = description.ToLower();

                // Parse plate creation
                if (lower.Contains("plate"))
                {
                    command.SketchSteps.Add(new PipelineStep
                    {
                        Description = "Create rectangle sketch",
                        Phase = ExecutionPhase.Sketch
                    });

                    command.ExtrudeSteps.Add(new PipelineStep
                    {
                        Description = "Extrude to create plate",
                        Phase = ExecutionPhase.Extrude
                    });
                }

                // Parse holes
                if (lower.Contains("hole"))
                {
                    int holeCount = ExtractNumber(lower, "hole", 4);
                    command.FeatureSteps.Add(new PipelineStep
                    {
                        Description = string.Format("Add {0} holes", holeCount),
                        Phase = ExecutionPhase.Features
                    });
                }

                // Parse fillets
                if (lower.Contains("fillet"))
                {
                    command.FeatureSteps.Add(new PipelineStep
                    {
                        Description = "Add fillets to edges",
                        Phase = ExecutionPhase.Features
                    });
                }

                // Parse chamfers
                if (lower.Contains("chamfer"))
                {
                    command.FeatureSteps.Add(new PipelineStep
                    {
                        Description = "Add chamfers to edges",
                        Phase = ExecutionPhase.Features
                    });
                }

                // Parse patterns
                if (lower.Contains("pattern"))
                {
                    command.FeatureSteps.Add(new PipelineStep
                    {
                        Description = "Create pattern",
                        Phase = ExecutionPhase.Features
                    });
                }

                Logger.LogSuccess(string.Format("Pipeline built: {0} steps", command.SketchSteps.Count + command.ExtrudeSteps.Count + command.FeatureSteps.Count + command.AssemblySteps.Count));

                return command;
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("BuildPipelineFromDescription failed: {0}", ex.Message));
                throw;
            }
        }

        private int ExtractNumber(string text, string keyword, int defaultValue)
        {
            try
            {
                int index = text.IndexOf(keyword);
                if (index > 0)
                {
                    string before = text.Substring(Math.Max(0, index - 10), Math.Min(10, index));
                    string[] words = before.Split(' ');
                    
                    for (int i = words.Length - 1; i >= 0; i--)
                    {
                        if (int.TryParse(words[i], out int number))
                            return number;
                    }
                }
            }
            catch { }

            return defaultValue;
        }
    }

    // ============================================================
    // PIPELINE DATA STRUCTURES
    // ============================================================

    public class PipelineCommand
    {
        public string Description { get; set; }
        public List<PipelineStep> SketchSteps { get; set; } = new List<PipelineStep>();
        public List<PipelineStep> ExtrudeSteps { get; set; } = new List<PipelineStep>();
        public List<PipelineStep> FeatureSteps { get; set; } = new List<PipelineStep>();
        public List<PipelineStep> AssemblySteps { get; set; } = new List<PipelineStep>();
    }

    public class PipelineStep
    {
        public string Description { get; set; }
        public ExecutionPhase Phase { get; set; }
        public Action Action { get; set; }
    }

    public enum ExecutionPhase
    {
        Sketch,
        Extrude,
        Features,
        Assembly
    }

    public class PipelineResult
    {
        public bool Success { get; set; }
        public string CommandDescription { get; set; }
        public string ErrorMessage { get; set; }
        public List<string> ExecutionLog { get; set; } = new List<string>();
    }
}
