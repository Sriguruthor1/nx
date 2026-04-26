using System;
using System.Collections.Generic;
using System.Linq;
using NXCadAgent.Core;
using NXCadAgent.Domain;
using NXCadAgent.AI;
using NXOpen;

namespace NXCadAgent.Application
{
    /// <summary>
    /// Enhanced Workflow Engine - Multi-step CAD automation
    /// Integrates AI parsing with action queue for complex workflows
    /// PRODUCTION-SAFE: Transaction rollback, timeout per step, deterministic execution
    /// 
    /// Example: "plate with holes and fillet"
    /// → Step 1: Create plate
    /// → Step 2: Add holes
    /// → Step 3: Add fillet
    /// </summary>
    public class EnhancedWorkflowEngine
    {
        private readonly EnhancedAIParser _aiParser;
        private readonly CommandExecutor _executor;
        private readonly ActionQueue _actionQueue;
        private readonly ContextManager _context;
        private readonly CheckpointSystem _checkpoint;
        private readonly GeometryValidator _geometryValidator;
        private readonly PerformanceOptimizer _performanceOptimizer;
        private readonly List<WorkflowStep> _steps;
        private readonly List<string> _stepLog;
        private readonly int _stepTimeoutMs;
        
        private int _currentStepIndex;
        private WorkflowState _state;

        public EnhancedWorkflowEngine(bool useAI = true, int stepTimeoutMs = 30000)
        {
            _aiParser = new EnhancedAIParser(useAI);
            _executor = new CommandExecutor(Session.GetSession(), stepTimeoutMs);
            _actionQueue = new ActionQueue();
            _context = ContextManager.Instance;
            _checkpoint = new CheckpointSystem();
            _geometryValidator = new GeometryValidator();
            _performanceOptimizer = new PerformanceOptimizer();
            _steps = new List<WorkflowStep>();
            _stepLog = new List<string>();
            _currentStepIndex = 0;
            _state = WorkflowState.Idle;
            _stepTimeoutMs = stepTimeoutMs;

            StructuredLogger.Log("EnhancedWorkflowEngine initialized", new { TimeoutMs = stepTimeoutMs });
        }

        // ============================================================
        // WORKFLOW EXECUTION
        // ============================================================

        /// <summary>
        /// Execute multi-step workflow from natural language
        /// Example: "create plate 100x50x10 with 4 holes and fillet"
        /// </summary>
        public WorkflowResult ExecuteWorkflow(string userInput)
        {
            using (ContextLock.Acquire("ExecuteWorkflow"))
            {
                try
                {
                    StructuredLogger.Log("Starting workflow", new { Input = userInput });
                    _state = WorkflowState.Running;
                    _currentStepIndex = 0;
                    _steps.Clear();
                    _stepLog.Clear();

                    // Validate work part
                    if (!_geometryValidator.HasValidWorkPart())
                    {
                        return CreateFailureResult("No valid work part available");
                    }

                    // Create checkpoint before workflow
                    bool checkpointCreated = _checkpoint.CreateCheckpoint();
                    StructuredLogger.Log("Checkpoint created", new { Success = checkpointCreated });

                    // Parse multi-step command
                    List<ParsedCommand> commands = ParseMultiStepCommand(userInput);
                    
                    if (commands.Count == 0)
                    {
                        _checkpoint.ClearCheckpoint();
                        return CreateFailureResult("No commands parsed from input");
                    }

                    StructuredLogger.Log("Commands parsed", new { Count = commands.Count });

                    // Build workflow steps
                    BuildWorkflowSteps(commands);

                    // Execute steps with performance optimization
                    WorkflowResult result;
                    using (_performanceOptimizer.SuppressUpdates())
                    {
                        result = ExecuteSteps();
                    }

                    _state = result.Success ? WorkflowState.Completed : WorkflowState.Failed;

                    // Handle failure - restore checkpoint
                    if (!result.Success && checkpointCreated)
                    {
                        StructuredLogger.LogWarning("Workflow failed, restoring checkpoint");
                        _checkpoint.RestoreCheckpoint();
                    }
                    else
                    {
                        _checkpoint.ClearCheckpoint();
                    }

                    StructuredLogger.Log("Workflow completed", new { Success = result.Success, Steps = result.CompletedSteps });
                    return result;
                }
                catch (Exception ex)
                {
                    _state = WorkflowState.Failed;
                    StructuredLogger.LogError("Workflow error", ex, new { Input = userInput });
                    
                    // Restore checkpoint on exception
                    if (_checkpoint.HasCheckpoint)
                    {
                        _checkpoint.RestoreCheckpoint();
                    }
                    
                    return CreateFailureResult(ex.Message);
                }
                finally
                {
                    StructuredLogger.Flush();
                }
            }
        }

        /// <summary>
        /// Execute workflow from pre-parsed commands
        /// </summary>
        public WorkflowResult ExecuteWorkflow(List<ParsedCommand> commands, string workflowName = "Workflow")
        {
            using (ContextLock.Acquire(workflowName))
            {
                try
                {
                    StructuredLogger.Log("Starting workflow", new { Name = workflowName, CommandCount = commands?.Count ?? 0 });
                    _state = WorkflowState.Running;
                    _currentStepIndex = 0;
                    _steps.Clear();
                    _stepLog.Clear();

                    if (commands == null || commands.Count == 0)
                    {
                        return CreateFailureResult("No commands provided");
                    }

                    // Validate work part
                    if (!_geometryValidator.HasValidWorkPart())
                    {
                        return CreateFailureResult("No valid work part available");
                    }

                    // Create checkpoint
                    bool checkpointCreated = _checkpoint.CreateCheckpoint();

                    // Build workflow steps
                    BuildWorkflowSteps(commands);

                    // Execute steps with performance optimization
                    WorkflowResult result;
                    using (_performanceOptimizer.SuppressUpdates())
                    {
                        result = ExecuteSteps();
                    }

                    _state = result.Success ? WorkflowState.Completed : WorkflowState.Failed;

                    // Handle failure
                    if (!result.Success && checkpointCreated)
                    {
                        _checkpoint.RestoreCheckpoint();
                    }
                    else
                    {
                        _checkpoint.ClearCheckpoint();
                    }

                    StructuredLogger.Log("Workflow completed", new { Name = workflowName, Success = result.Success });
                    return result;
                }
                catch (Exception ex)
                {
                    _state = WorkflowState.Failed;
                    StructuredLogger.LogError("Workflow error", ex, new { Name = workflowName });
                    
                    if (_checkpoint.HasCheckpoint)
                    {
                        _checkpoint.RestoreCheckpoint();
                    }
                    
                    return CreateFailureResult(ex.Message);
                }
                finally
                {
                    StructuredLogger.Flush();
                }
            }
        }

        // ============================================================
        // MULTI-STEP PARSING
        // ============================================================

        /// <summary>
        /// Parse complex multi-step command
        /// Example: "plate 100x50x10 with 4 holes diameter 10 and fillet radius 2"
        /// </summary>
        private List<ParsedCommand> ParseMultiStepCommand(string userInput)
        {
            List<ParsedCommand> commands = new List<ParsedCommand>();
            string lower = userInput.ToLower();

            LogStep("Parsing multi-step command...");

            // Extract dimensions
            double[] dimensions = ExtractAllNumbers(userInput);
            int dimIndex = 0;

            // Step 1: Plate/Box/Block
            if (lower.Contains("plate") || lower.Contains("box") || lower.Contains("block"))
            {
                if (dimensions.Length >= 3)
                {
                    commands.Add(new ParsedCommand
                    {
                        Intent = "create_plate",
                        Length = dimensions[dimIndex++],
                        Width = dimensions[dimIndex++],
                        Height = dimensions[dimIndex++],
                        IsValid = true
                    });
                    LogStep($"Added: create_plate");
                }
            }

            // Step 2: Holes
            if (lower.Contains("hole"))
            {
                int holeCount = ExtractHoleCount(lower);
                double diameter = ExtractDiameter(lower, dimensions, ref dimIndex);

                commands.Add(new ParsedCommand
                {
                    Intent = "create_holes",
                    Diameter = diameter,
                    IsValid = true
                });
                LogStep($"Added: create_holes (count={holeCount}, diameter={diameter})");

                // Store hole count in context
                _context.StoreDimension("HoleCount", holeCount);
            }

            // Step 3: Fillet
            if (lower.Contains("fillet"))
            {
                double radius = ExtractRadius(lower, dimensions, ref dimIndex, 2.0);

                commands.Add(new ParsedCommand
                {
                    Intent = "create_fillet",
                    Radius = radius,
                    IsValid = true
                });
                LogStep($"Added: create_fillet (radius={radius})");
            }

            // Step 4: Chamfer
            if (lower.Contains("chamfer"))
            {
                double distance = ExtractDistance(lower, dimensions, ref dimIndex, 1.5);

                commands.Add(new ParsedCommand
                {
                    Intent = "create_chamfer",
                    Radius = distance, // Using Radius field for distance
                    IsValid = true
                });
                LogStep($"Added: create_chamfer (distance={distance})");
            }

            // Step 5: Cylinder
            if (lower.Contains("cylinder"))
            {
                double cylDiameter = ExtractDiameter(lower, dimensions, ref dimIndex);
                double cylHeight = ExtractHeight(lower, dimensions, ref dimIndex);

                commands.Add(new ParsedCommand
                {
                    Intent = "create_cylinder",
                    Diameter = cylDiameter,
                    Height = cylHeight,
                    IsValid = true
                });
                LogStep($"Added: create_cylinder (diameter={cylDiameter}, height={cylHeight})");
            }

            // Step 6: Pattern
            if (lower.Contains("pattern"))
            {
                int countX = ExtractPatternCount(lower, "x", 2);
                int countY = ExtractPatternCount(lower, "y", 2);
                double spacingX = ExtractSpacing(lower, "spacingx", 50);
                double spacingY = ExtractSpacing(lower, "spacingy", 50);

                commands.Add(new ParsedCommand
                {
                    Intent = "create_pattern",
                    Length = countX,     // Using Length for countX
                    Width = countY,      // Using Width for countY
                    Height = spacingX,   // Using Height for spacingX
                    Diameter = spacingY, // Using Diameter for spacingY
                    IsValid = true
                });
                LogStep($"Added: create_pattern ({countX}x{countY}, spacing {spacingX}x{spacingY})");
            }

            LogStep($"Parsed {commands.Count} commands");
            return commands;
        }

        // ============================================================
        // WORKFLOW STEP BUILDING
        // ============================================================

        private void BuildWorkflowSteps(List<ParsedCommand> commands)
        {
            _steps.Clear();

            for (int i = 0; i < commands.Count; i++)
            {
                ParsedCommand cmd = commands[i];
                
                WorkflowStep step = new WorkflowStep
                {
                    StepNumber = i + 1,
                    Command = cmd,
                    Status = StepStatus.Pending,
                    Description = GetStepDescription(cmd)
                };

                _steps.Add(step);
                LogStep($"Step {step.StepNumber}: {step.Description}");
            }
        }

        private string GetStepDescription(ParsedCommand cmd)
        {
            switch (cmd.Intent)
            {
                case "create_plate":
                    return $"Create plate {cmd.Length}x{cmd.Width}x{cmd.Height}mm";
                
                case "create_holes":
                    int count = (int)_context.GetDimension("HoleCount", 1);
                    return $"Add {count} hole(s) diameter {cmd.Diameter}mm";
                
                case "create_fillet":
                    return $"Add fillet radius {cmd.Radius}mm";
                
                case "create_chamfer":
                    return $"Add chamfer distance {cmd.Radius}mm";
                
                case "create_pattern":
                    int countX = (int)cmd.Length;
                    int countY = (int)cmd.Width;
                    return $"Create pattern {countX}x{countY}";
                
                case "create_cylinder":
                    return $"Create cylinder diameter {cmd.Diameter}mm height {cmd.Height}mm";
                
                case "sketch_rectangle":
                    return $"Sketch rectangle {cmd.Length}x{cmd.Width}mm";
                
                case "extrude":
                    return $"Extrude {cmd.Height}mm";
                
                default:
                    return cmd.Intent;
            }
        }

        // ============================================================
        // STEP EXECUTION
        // ============================================================

        private WorkflowResult ExecuteSteps()
        {
            WorkflowResult result = new WorkflowResult
            {
                TotalSteps = _steps.Count,
                Steps = _steps
            };

            foreach (WorkflowStep step in _steps)
            {
                _currentStepIndex = step.StepNumber - 1;
                
                StructuredLogger.LogStep(step.Description, step.StepNumber, _steps.Count);
                step.Status = StepStatus.Running;

                try
                {
                    // Execute command with timeout
                    ExecutionResult execResult = _executor.Execute(step.Command, _stepTimeoutMs);
                    _performanceOptimizer.IncrementOperationCount();

                    if (execResult.Success)
                    {
                        step.Status = StepStatus.Completed;
                        result.CompletedSteps++;
                        StructuredLogger.Log("Step completed", new { StepNumber = step.StepNumber, Description = step.Description });
                    }
                    else
                    {
                        step.Status = StepStatus.Failed;
                        step.ErrorMessage = execResult.ErrorMessage;
                        result.FailedSteps++;
                        StructuredLogger.LogError("Step failed", new Exception(execResult.ErrorMessage), new { StepNumber = step.StepNumber });

                        // Stop on error
                        result.StoppedOnError = true;
                        result.ErrorMessage = execResult.ErrorMessage;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    step.Status = StepStatus.Failed;
                    step.ErrorMessage = ex.Message;
                    result.FailedSteps++;
                    StructuredLogger.LogError("Step exception", ex, new { StepNumber = step.StepNumber });

                    result.StoppedOnError = true;
                    result.ErrorMessage = ex.Message;
                    break;
                }
            }

            result.Success = result.FailedSteps == 0;
            result.StepLog = new List<string>(_stepLog);

            // Optimize final refresh
            _performanceOptimizer.OptimizeRefresh();

            return result;
        }

        private ExecutionResult ExecuteCommand(ParsedCommand command)
        {
            // Handle special intents
            switch (command.Intent)
            {
                case "create_holes":
                    return ExecuteCreateHoles(command);
                
                case "create_fillet":
                    return ExecuteCreateFillet(command);
                
                case "create_chamfer":
                    return ExecuteCreateChamfer(command);
                
                case "create_pattern":
                    return ExecuteCreatePattern(command);
                
                case "create_cylinder":
                    return ExecuteCreateCylinder(command);
                
                default:
                    // Use standard executor
                    return _executor.Execute(command);
            }
        }

        // ============================================================
        // SPECIAL COMMAND EXECUTION
        // ============================================================

        private ExecutionResult ExecuteCreateHoles(ParsedCommand cmd)
        {
            try
            {
                int count = (int)_context.GetDimension("HoleCount", 1);
                HoleService service = new HoleService();

                for (int i = 0; i < count; i++)
                {
                    var hole = service.CreateHole(cmd.Diameter);
                    _context.LastCreatedFeature = hole;
                }

                _context.StoreDimension("HoleDiameter", cmd.Diameter);

                return new ExecutionResult
                {
                    Success = true,
                    Message = $"Created {count} hole(s) diameter {cmd.Diameter}mm"
                };
            }
            catch (Exception ex)
            {
                return new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = $"Hole creation failed: {ex.Message}"
                };
            }
        }

        private ExecutionResult ExecuteCreateFillet(ParsedCommand cmd)
        {
            try
            {
                FeatureBuilderService service = new FeatureBuilderService();
                var fillet = service.CreateFillet(cmd.Radius);
                _context.LastCreatedFeature = fillet;
                _context.StoreDimension("FilletRadius", cmd.Radius);

                return new ExecutionResult
                {
                    Success = true,
                    Message = $"Created fillet radius {cmd.Radius}mm",
                    CreatedFeature = fillet
                };
            }
            catch (Exception ex)
            {
                return new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = $"Fillet creation failed: {ex.Message}"
                };
            }
        }

        private ExecutionResult ExecuteCreateChamfer(ParsedCommand cmd)
        {
            try
            {
                FeatureBuilderService service = new FeatureBuilderService();
                var chamfer = service.CreateChamfer(cmd.Radius);
                _context.LastCreatedFeature = chamfer;
                _context.StoreDimension("ChamferDistance", cmd.Radius);

                return new ExecutionResult
                {
                    Success = true,
                    Message = $"Created chamfer distance {cmd.Radius}mm",
                    CreatedFeature = chamfer
                };
            }
            catch (Exception ex)
            {
                return new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = $"Chamfer creation failed: {ex.Message}"
                };
            }
        }

        private ExecutionResult ExecuteCreatePattern(ParsedCommand cmd)
        {
            try
            {
                int countX = (int)cmd.Length;
                int countY = (int)cmd.Width;
                double spacingX = cmd.Height > 0 ? cmd.Height : 50;
                double spacingY = cmd.Diameter > 0 ? cmd.Diameter : 50;
                
                FeatureBuilderService service = new FeatureBuilderService();
                var pattern = service.PatternFeature(countX, countY, spacingX, spacingY);
                _context.LastCreatedFeature = pattern;
                _context.StoreDimensions(new Dictionary<string, double>
                {
                    { "PatternCountX", countX },
                    { "PatternCountY", countY },
                    { "PatternSpacingX", spacingX },
                    { "PatternSpacingY", spacingY }
                });

                return new ExecutionResult
                {
                    Success = true,
                    Message = $"Created pattern {countX}x{countY} with spacing {spacingX}x{spacingY}mm",
                    CreatedFeature = pattern
                };
            }
            catch (Exception ex)
            {
                return new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = $"Pattern creation failed: {ex.Message}"
                };
            }
        }

        private ExecutionResult ExecuteCreateCylinder(ParsedCommand cmd)
        {
            try
            {
                if (cmd.Diameter <= 0 || cmd.Height <= 0)
                {
                    return new ExecutionResult
                    {
                        Success = false,
                        ErrorMessage = "Invalid dimensions for cylinder"
                    };
                }

                FeatureBuilderService service = new FeatureBuilderService();
                var result = service.CreateCylinder(cmd.Diameter, cmd.Height);

                if (result.Success)
                {
                    _context.LastCreatedFeature = result.Feature;
                    _context.StoreDimensions(new Dictionary<string, double>
                    {
                        { "CylinderDiameter", cmd.Diameter },
                        { "CylinderHeight", cmd.Height }
                    });
                }

                return new ExecutionResult
                {
                    Success = result.Success,
                    Message = $"Created cylinder diameter {cmd.Diameter}mm height {cmd.Height}mm",
                    CreatedFeature = result.Feature
                };
            }
            catch (Exception ex)
            {
                return new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = $"Cylinder creation failed: {ex.Message}"
                };
            }
        }

        // ============================================================
        // STEP-BY-STEP EXECUTION
        // ============================================================

        /// <summary>
        /// Execute next step only
        /// </summary>
        public StepResult ExecuteNextStep()
        {
            if (_currentStepIndex >= _steps.Count)
            {
                return new StepResult
                {
                    Success = false,
                    Message = "No more steps to execute"
                };
            }

            WorkflowStep step = _steps[_currentStepIndex];
            LogStep($"Executing Step {step.StepNumber}: {step.Description}");
            
            step.Status = StepStatus.Running;

            try
            {
                ExecutionResult result = ExecuteCommand(step.Command);

                if (result.Success)
                {
                    step.Status = StepStatus.Completed;
                    LogStep($"✓ Step {step.StepNumber} completed");
                    _currentStepIndex++;

                    return new StepResult
                    {
                        Success = true,
                        Message = result.Message,
                        StepNumber = step.StepNumber,
                        HasMoreSteps = _currentStepIndex < _steps.Count
                    };
                }
                else
                {
                    step.Status = StepStatus.Failed;
                    step.ErrorMessage = result.ErrorMessage;
                    LogStep($"✗ Step {step.StepNumber} failed: {result.ErrorMessage}");

                    return new StepResult
                    {
                        Success = false,
                        Message = result.ErrorMessage,
                        StepNumber = step.StepNumber,
                        HasMoreSteps = false
                    };
                }
            }
            catch (Exception ex)
            {
                step.Status = StepStatus.Failed;
                step.ErrorMessage = ex.Message;
                LogStep($"✗ Step {step.StepNumber} error: {ex.Message}");

                return new StepResult
                {
                    Success = false,
                    Message = ex.Message,
                    StepNumber = step.StepNumber,
                    HasMoreSteps = false
                };
            }
        }

        /// <summary>
        /// Prepare workflow without executing
        /// </summary>
        public List<WorkflowStep> PrepareWorkflow(string userInput)
        {
            _steps.Clear();
            _stepLog.Clear();

            List<ParsedCommand> commands = ParseMultiStepCommand(userInput);
            BuildWorkflowSteps(commands);

            return new List<WorkflowStep>(_steps);
        }

        // ============================================================
        // PARSING HELPERS
        // ============================================================

        private double[] ExtractAllNumbers(string text)
        {
            List<double> numbers = new List<double>();
            string[] parts = text.Split(new[] { ' ', 'x', 'X', ',', '*' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string part in parts)
            {
                if (double.TryParse(part, out double value))
                {
                    numbers.Add(value);
                }
            }

            return numbers.ToArray();
        }

        private int ExtractHoleCount(string text)
        {
            string[] words = text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Contains("hole") && i > 0)
                {
                    if (int.TryParse(words[i - 1], out int count))
                        return count;
                }
            }
            return 1; // Default
        }

        private double ExtractDiameter(string text, double[] dimensions, ref int index)
        {
            if (text.Contains("diameter") || text.Contains("dia"))
            {
                string[] words = text.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    if ((words[i].Contains("diameter") || words[i].Contains("dia")) && i + 1 < words.Length)
                    {
                        if (double.TryParse(words[i + 1], out double dia))
                            return dia;
                    }
                }
            }

            // Use next dimension
            if (index < dimensions.Length)
                return dimensions[index++];

            return 10.0; // Default
        }

        private double ExtractRadius(string text, double[] dimensions, ref int index, double defaultValue)
        {
            if (text.Contains("radius"))
            {
                string[] words = text.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    if (words[i].Contains("radius") && i + 1 < words.Length)
                    {
                        if (double.TryParse(words[i + 1], out double rad))
                            return rad;
                    }
                }
            }

            if (index < dimensions.Length)
                return dimensions[index++];

            return defaultValue;
        }

        private double ExtractDistance(string text, double[] dimensions, ref int index, double defaultValue)
        {
            if (text.Contains("distance") || text.Contains("dist"))
            {
                string[] words = text.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    if ((words[i].Contains("distance") || words[i].Contains("dist")) && i + 1 < words.Length)
                    {
                        if (double.TryParse(words[i + 1], out double dist))
                            return dist;
                    }
                }
            }

            if (index < dimensions.Length)
                return dimensions[index++];

            return defaultValue;
        }

        private int ExtractPatternCount(string text, string axis, int defaultValue)
        {
            string pattern = $"{axis}=";
            if (text.Contains(pattern))
            {
                int index = text.IndexOf(pattern);
                string after = text.Substring(index + pattern.Length);
                string[] words = after.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                
                if (words.Length > 0 && int.TryParse(words[0], out int count))
                    return count;
            }

            return defaultValue;
        }

        private double ExtractHeight(string text, double[] dimensions, ref int index)
        {
            if (text.Contains("height"))
            {
                string[] words = text.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    if (words[i].Contains("height") && i + 1 < words.Length)
                    {
                        if (double.TryParse(words[i + 1], out double h))
                            return h;
                    }
                }
            }

            if (index < dimensions.Length)
                return dimensions[index++];

            return 100.0; // Default height
        }

        private double ExtractSpacing(string text, string keyword, double defaultValue)
        {
            if (text.Contains(keyword))
            {
                string[] words = text.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    if (words[i].Contains(keyword) && i + 1 < words.Length)
                    {
                        if (double.TryParse(words[i + 1], out double spacing))
                            return spacing;
                    }
                }
            }

            return defaultValue;
        }

        // ============================================================
        // LOGGING
        // ============================================================

        private void LogStep(string message)
        {
            string timestamped = $"[{DateTime.Now:HH:mm:ss}] {message}";
            _stepLog.Add(timestamped);
        }

        // ============================================================
        // QUERIES
        // ============================================================

        public WorkflowState State => _state;
        public int CurrentStepIndex => _currentStepIndex;
        public int TotalSteps => _steps.Count;
        public List<WorkflowStep> Steps => new List<WorkflowStep>(_steps);
        public List<string> StepLog => new List<string>(_stepLog);

        // ============================================================
        // HELPERS
        // ============================================================

        private WorkflowResult CreateFailureResult(string errorMessage)
        {
            return new WorkflowResult
            {
                Success = false,
                ErrorMessage = errorMessage,
                StepLog = new List<string>(_stepLog),
                Steps = new List<WorkflowStep>(_steps)
            };
        }

        public void Reset()
        {
            _steps.Clear();
            _stepLog.Clear();
            _currentStepIndex = 0;
            _state = WorkflowState.Idle;
            _actionQueue.Clear();
            LogStep("Workflow engine reset");
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public class WorkflowStep
    {
        public int StepNumber { get; set; }
        public ParsedCommand Command { get; set; }
        public StepStatus Status { get; set; }
        public string Description { get; set; }
        public string ErrorMessage { get; set; }

        public override string ToString()
        {
            string statusIcon = Status == StepStatus.Completed ? "✓" :
                               Status == StepStatus.Failed ? "✗" :
                               Status == StepStatus.Running ? "▶" : "○";
            
            return $"[{StepNumber}] {statusIcon} {Description}";
        }
    }

    public class WorkflowResult
    {
        public bool Success { get; set; }
        public int TotalSteps { get; set; }
        public int CompletedSteps { get; set; }
        public int FailedSteps { get; set; }
        public bool StoppedOnError { get; set; }
        public string ErrorMessage { get; set; }
        public List<WorkflowStep> Steps { get; set; }
        public List<string> StepLog { get; set; }

        public WorkflowResult()
        {
            Steps = new List<WorkflowStep>();
            StepLog = new List<string>();
        }

        public override string ToString()
        {
            return $"Workflow: {CompletedSteps}/{TotalSteps} completed, {FailedSteps} failed";
        }
    }

    public class StepResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int StepNumber { get; set; }
        public bool HasMoreSteps { get; set; }
    }

    public enum WorkflowState
    {
        Idle,
        Running,
        Completed,
        Failed
    }

    public enum StepStatus
    {
        Pending,
        Running,
        Completed,
        Failed,
        Skipped
    }
}
