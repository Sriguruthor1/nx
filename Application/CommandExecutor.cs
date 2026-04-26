using System;
using System.Collections.Generic;
using NXCadAgent.Core;
using NXCadAgent.Domain;
using NXCadAgent.AI;
using NXOpen;

namespace NXCadAgent.Application
{
    /// <summary>
    /// Command Executor - Executes parsed commands
    /// Takes JSON data from AI layer and performs NX operations
    /// SEPARATION: AI returns data → Executor performs actions
    /// PRODUCTION-SAFE: Transaction rollback, safety checks, retry, thread-safe
    /// </summary>
    public class CommandExecutor
    {
        private readonly ContextManager _context;
        private readonly ExecutionStatus _status;
        private readonly TransactionManager _transaction;
        private readonly NXSafetyValidator _validator;
        private readonly RetryPolicy _retryPolicy;
        private readonly ThreadSafeExecutor _threadSafe;

        public CommandExecutor(Session session = null, int stepTimeoutMs = 30000)
        {
            _context = ContextManager.Instance;
            _status = ExecutionStatus.Instance;
            
            var nxSession = session ?? Session.GetSession();
            _transaction = new TransactionManager(nxSession);
            _validator = new NXSafetyValidator(nxSession);
            _retryPolicy = new RetryPolicy(maxRetries: 3, initialDelayMs: 100);
            _threadSafe = new ThreadSafeExecutor(defaultTimeoutMs: stepTimeoutMs);
            
            Logger.Log("CommandExecutor initialized with production-safe components");
        }

        /// <summary>
        /// Execute parsed command with production-safe guarantees
        /// Thread-safe, transactional, with retry and timeout
        /// Tracks execution in history and status
        /// </summary>
        public ExecutionResult Execute(ParsedCommand command, int? timeoutMs = null)
        {
            if (command == null || !command.IsValid)
            {
                var result = new ExecutionResult
                {
                    Success = false,
                    ErrorMessage = command?.ErrorMessage ?? "Invalid command"
                };
                
                CommandHistory.Instance.AddEntry(
                    command?.Intent ?? "unknown",
                    command?.Intent ?? "unknown",
                    false,
                    null,
                    result.ErrorMessage
                );
                
                return result;
            }

            var statusTracker = ExecutionStatusTracker.Instance;
            statusTracker.StartOperation(command.Intent);

            return _threadSafe.Execute(() =>
            {
                // Pre-execution safety checks
                var sessionCheck = _validator.ValidateSession();
                if (!sessionCheck.IsValid)
                {
                    var result = ExecutionResult.Fail($"Safety check failed: {sessionCheck.Message}");
                    statusTracker.FailOperation(result.ErrorMessage);
                    CommandHistory.Instance.AddEntry(command.Intent, command.Intent, false, null, result.ErrorMessage);
                    return result;
                }

                var workPartCheck = _validator.ValidateWorkPart();
                if (!workPartCheck.IsValid)
                {
                    var result = ExecutionResult.Fail($"Safety check failed: {workPartCheck.Message}");
                    statusTracker.FailOperation(result.ErrorMessage);
                    CommandHistory.Instance.AddEntry(command.Intent, command.Intent, false, null, result.ErrorMessage);
                    return result;
                }

                _transaction.BeginTransaction();

                try
                {
                    Logger.Log($"Executing: {command.Intent}");
                    _status.StartOperation(command.Intent);

                    ExecutionResult result = _retryPolicy.Execute(() =>
                    {
                        switch (command.Intent)
                        {
                            case "create_plate":
                                return ExecuteCreatePlate(command);

                            case "create_hole":
                                return ExecuteCreateHole(command);

                            case "sketch_rectangle":
                                return ExecuteSketchRectangle(command);

                            case "extrude":
                                return ExecuteExtrude(command);

                            case "create_cylinder":
                                return ExecuteCreateCylinder(command);

                            case "create_pattern":
                                return ExecuteCreatePattern(command);

                            case "create_fillet":
                                return ExecuteCreateFillet(command);

                            case "create_chamfer":
                                return ExecuteCreateChamfer(command);

                            default:
                                return new ExecutionResult
                                {
                                    Success = false,
                                    ErrorMessage = $"Unknown intent: {command.Intent}"
                                };
                        }
                    });

                    if (result.Success)
                    {
                        _transaction.Commit();
                        _status.MarkSuccess();
                        statusTracker.CompleteOperation(result.Message);
                        Logger.LogSuccess($"Executed: {command.Intent}");
                        
                        CommandHistory.Instance.AddEntry(
                            command.Intent,
                            command.Intent,
                            true,
                            result.Message
                        );
                    }
                    else
                    {
                        _transaction.Rollback();
                        _status.MarkFailure(result.ErrorMessage);
                        statusTracker.FailOperation(result.ErrorMessage);
                        Logger.LogError($"Execution failed: {result.ErrorMessage}");
                        
                        CommandHistory.Instance.AddEntry(
                            command.Intent,
                            command.Intent,
                            false,
                            null,
                            result.ErrorMessage
                        );
                    }

                    return result;
                }
                catch (Exception ex)
                {
                    _transaction.Rollback();
                    _status.MarkFailure(ex.Message);
                    statusTracker.FailOperation(ex.Message);
                    Logger.LogError($"Execution error: {ex.Message}");

                    CommandHistory.Instance.AddEntry(
                        command.Intent,
                        command.Intent,
                        false,
                        null,
                        ex.Message
                    );

                    return new ExecutionResult
                    {
                        Success = false,
                        ErrorMessage = ex.Message
                    };
                }
            }, timeoutMs);
        }

        // ============================================================
        // EXECUTION METHODS
        // ============================================================

        private ExecutionResult ExecuteCreatePlate(ParsedCommand cmd)
        {
            var lengthCheck = _validator.ValidateDimensions(cmd.Length, "Length");
            if (!lengthCheck.IsValid) return ExecutionResult.Fail(lengthCheck.Message);

            var widthCheck = _validator.ValidateDimensions(cmd.Width, "Width");
            if (!widthCheck.IsValid) return ExecutionResult.Fail(widthCheck.Message);

            var heightCheck = _validator.ValidateDimensions(cmd.Height, "Height");
            if (!heightCheck.IsValid) return ExecutionResult.Fail(heightCheck.Message);

            PlateService service = new PlateService();
            var result = service.CreatePlate(cmd.Length, cmd.Width, cmd.Height);

            if (result.Success)
            {
                _transaction.RegisterCreatedObject(result.Feature as NXObject);
                _context.LastCreatedFeature = result.Feature;
                _context.StoreDimensions(new Dictionary<string, double>
                {
                    { "PlateLength", cmd.Length },
                    { "PlateWidth", cmd.Width },
                    { "PlateHeight", cmd.Height }
                });
            }

            return new ExecutionResult
            {
                Success = result.Success,
                Message = $"Created plate {cmd.Length}x{cmd.Width}x{cmd.Height}mm",
                CreatedFeature = result.Feature
            };
        }

        private ExecutionResult ExecuteCreateHole(ParsedCommand cmd)
        {
            var diameterCheck = _validator.ValidateDimensions(cmd.Diameter, "Diameter");
            if (!diameterCheck.IsValid) return ExecutionResult.Fail(diameterCheck.Message);

            HoleService service = new HoleService();
            var hole = service.CreateHole(cmd.Diameter);

            _transaction.RegisterCreatedObject(hole as NXObject);
            _context.LastCreatedFeature = hole;
            _context.StoreDimension("HoleDiameter", cmd.Diameter);

            return new ExecutionResult
            {
                Success = true,
                Message = $"Created hole with diameter {cmd.Diameter}mm",
                CreatedFeature = hole
            };
        }

        private ExecutionResult ExecuteSketchRectangle(ParsedCommand cmd)
        {
            var lengthCheck = _validator.ValidateDimensions(cmd.Length, "Length");
            if (!lengthCheck.IsValid) return ExecutionResult.Fail(lengthCheck.Message);

            var widthCheck = _validator.ValidateDimensions(cmd.Width, "Width");
            if (!widthCheck.IsValid) return ExecutionResult.Fail(widthCheck.Message);

            SketchService service = new SketchService();
            var sketch = service.CreateRectangle(cmd.Length, cmd.Width);

            _transaction.RegisterCreatedObject(sketch as NXObject);
            _context.LastCreatedFeature = sketch;
            _context.StoreDimensions(new Dictionary<string, double>
            {
                { "RectangleLength", cmd.Length },
                { "RectangleWidth", cmd.Width }
            });

            return new ExecutionResult
            {
                Success = true,
                Message = $"Created rectangle {cmd.Length}x{cmd.Width}mm",
                CreatedFeature = sketch
            };
        }

        private ExecutionResult ExecuteExtrude(ParsedCommand cmd)
        {
            var heightCheck = _validator.ValidateDimensions(cmd.Height, "Height");
            if (!heightCheck.IsValid) return ExecutionResult.Fail(heightCheck.Message);

            ExtrudeService service = new ExtrudeService();
            var extrude = service.ExtrudeSketch(cmd.Height);

            _transaction.RegisterCreatedObject(extrude as NXObject);
            _context.LastCreatedFeature = extrude;
            _context.StoreDimension("ExtrudeHeight", cmd.Height);

            return new ExecutionResult
            {
                Success = true,
                Message = $"Extruded {cmd.Height}mm",
                CreatedFeature = extrude
            };
        }

        private ExecutionResult ExecuteCreateCylinder(ParsedCommand cmd)
        {
            var diameterCheck = _validator.ValidateDimensions(cmd.Diameter, "Diameter");
            if (!diameterCheck.IsValid) return ExecutionResult.Fail(diameterCheck.Message);

            var heightCheck = _validator.ValidateDimensions(cmd.Height, "Height");
            if (!heightCheck.IsValid) return ExecutionResult.Fail(heightCheck.Message);

            FeatureBuilderService service = new FeatureBuilderService();
            var result = service.CreateCylinder(cmd.Diameter, cmd.Height);

            if (result.Success)
            {
                _transaction.RegisterCreatedObject(result.Feature as NXObject);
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

        private ExecutionResult ExecuteCreatePattern(ParsedCommand cmd)
        {
            int countX = (int)cmd.Length;
            int countY = (int)cmd.Width;
            double spacingX = cmd.Height > 0 ? cmd.Height : 50;
            double spacingY = cmd.Diameter > 0 ? cmd.Diameter : 50;

            if (countX < 1 || countY < 1)
                return ExecutionResult.Fail("Pattern count must be at least 1");

            var spacingXCheck = _validator.ValidateDimensions(spacingX, "SpacingX");
            if (!spacingXCheck.IsValid) return ExecutionResult.Fail(spacingXCheck.Message);

            var spacingYCheck = _validator.ValidateDimensions(spacingY, "SpacingY");
            if (!spacingYCheck.IsValid) return ExecutionResult.Fail(spacingYCheck.Message);

            FeatureBuilderService service = new FeatureBuilderService();
            var pattern = service.PatternFeature(countX, countY, spacingX, spacingY);

            _transaction.RegisterCreatedObject(pattern as NXObject);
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

        private ExecutionResult ExecuteCreateFillet(ParsedCommand cmd)
        {
            var radiusCheck = _validator.ValidateDimensions(cmd.Radius, "Radius", min: 0.1, max: 1000);
            if (!radiusCheck.IsValid) return ExecutionResult.Fail(radiusCheck.Message);

            FeatureBuilderService service = new FeatureBuilderService();
            var fillet = service.CreateFillet(cmd.Radius);

            _transaction.RegisterCreatedObject(fillet as NXObject);
            _context.LastCreatedFeature = fillet;
            _context.StoreDimension("FilletRadius", cmd.Radius);

            return new ExecutionResult
            {
                Success = true,
                Message = $"Created fillet radius {cmd.Radius}mm",
                CreatedFeature = fillet
            };
        }

        private ExecutionResult ExecuteCreateChamfer(ParsedCommand cmd)
        {
            var distanceCheck = _validator.ValidateDimensions(cmd.Radius, "Distance", min: 0.1, max: 1000);
            if (!distanceCheck.IsValid) return ExecutionResult.Fail(distanceCheck.Message);

            FeatureBuilderService service = new FeatureBuilderService();
            var chamfer = service.CreateChamfer(cmd.Radius);

            _transaction.RegisterCreatedObject(chamfer as NXObject);
            _context.LastCreatedFeature = chamfer;
            _context.StoreDimension("ChamferDistance", cmd.Radius);

            return new ExecutionResult
            {
                Success = true,
                Message = $"Created chamfer distance {cmd.Radius}mm",
                CreatedFeature = chamfer
            };
        }
    }

    // ============================================================
    // EXECUTION RESULT
    // ============================================================

    /// <summary>
    /// Result of command execution
    /// </summary>
    public class ExecutionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string ErrorMessage { get; set; }
        public object CreatedFeature { get; set; }

        public ExecutionResult()
        {
            Success = false;
        }

        public static ExecutionResult Fail(string errorMessage)
        {
            return new ExecutionResult
            {
                Success = false,
                ErrorMessage = errorMessage
            };
        }

        public override string ToString()
        {
            return Success ? $"Success: {Message}" : $"Failed: {ErrorMessage}";
        }
    }
}
