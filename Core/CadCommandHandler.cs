using System;
using System.Collections.Generic;
using System.Linq;
using NXOpen;
using NXOpen.Features;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Central command handler for NX CAD automation
    /// Processes structured commands and routes to appropriate functions
    /// 
    /// Command formats:
    ///   - "plate <length> <width> <height>" - Create rectangle + extrude
    ///   - "hole <diameter>" - Create hole on top face
    ///   - "rectangle <length> <width>" - Create sketch rectangle only
    ///   - "extrude <height>" - Extrude current sketch
    /// </summary>
    public class CadCommandHandler
    {
        private readonly CadOperations _cadOps;
        private Dictionary<string, double> _lastOperationParams;

        public CadCommandHandler()
        {
            _cadOps = new CadOperations();
            _lastOperationParams = new Dictionary<string, double>();
        }

        /// <summary>
        /// Execute command in format: "command param1 param2 param3..."
        /// </summary>
        public CommandResult ExecuteCommand(string commandInput)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(commandInput))
                    throw new ArgumentException("Command cannot be empty");

                Logger.Log("\n========== COMMAND EXECUTION ==========");
                Logger.Log($"Input: {commandInput}");

                string[] parts = commandInput.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                    throw new ArgumentException("Invalid command format");

                string command = parts[0].ToLowerInvariant();
                double[] parameters = ExtractParameters(parts.Skip(1).ToArray());

                CommandResult result = null;

                switch (command)
                {
                    case "plate":
                        result = ExecutePlateCommand(parameters);
                        break;

                    case "hole":
                        result = ExecuteHoleCommand(parameters);
                        break;

                    case "rectangle":
                        result = ExecuteRectangleCommand(parameters);
                        break;

                    case "extrude":
                        result = ExecuteExtrudeCommand(parameters);
                        break;

                    default:
                        throw new ArgumentException($"Unknown command: {command}");
                }

                Logger.LogSuccess("Command executed successfully!");
                Logger.Log("========================================\n");
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError($"ExecuteCommand failed: {ex.Message}");
                return new CommandResult 
                { 
                    Success = false, 
                    Message = ex.Message,
                    OperationType = "Unknown"
                };
            }
        }

        // ============================================================
        // COMMAND IMPLEMENTATIONS
        // ============================================================

        /// <summary>
        /// PLATE COMMAND: Create rectangle + extrude
        /// Format: "plate <length> <width> <height>"
        /// Example: "plate 100 50 10"
        /// 
        /// Operations:
        /// 1. CreateSketchRectangle(length, width)
        /// 2. ExtrudeBody(height)
        /// </summary>
        private CommandResult ExecutePlateCommand(double[] parameters)
        {
            try
            {
                Logger.Log("\n--- PLATE COMMAND ---");

                if (parameters.Length < 3)
                    throw new ArgumentException("Plate command requires 3 parameters: length, width, height");

                double length = parameters[0];
                double width = parameters[1];
                double height = parameters[2];

                if (length <= 0 || width <= 0 || height <= 0)
                    throw new ArgumentException("All plate dimensions must be positive");

                Logger.Log($"Plate dimensions: length={length}, width={width}, height={height}");

                // Step 1: Create rectangle sketch
                Logger.Log("\nStep 1 of 2: Creating rectangle sketch...");
                Sketch rectSketch = _cadOps.CreateSketchRectangle(length, width);
                Logger.LogSuccess($"Rectangle sketch created: {rectSketch.Name}");

                // Step 2: Extrude body
                Logger.Log("Step 2 of 2: Extruding body...");
                Feature extrudeFeature = _cadOps.ExtrudeBody(height);
                Logger.LogSuccess($"Body extruded: {extrudeFeature.Name}");

                // Store operation params
                _lastOperationParams.Clear();
                _lastOperationParams["length"] = length;
                _lastOperationParams["width"] = width;
                _lastOperationParams["height"] = height;

                return new CommandResult
                {
                    Success = true,
                    Message = $"Plate created: {length} x {width} x {height}mm",
                    OperationType = "Plate",
                    SketchName = rectSketch.Name,
                    FeatureName = extrudeFeature.Name,
                    Parameters = new Dictionary<string, object>
                    {
                        { "length", length },
                        { "width", width },
                        { "height", height }
                    }
                };
            }
            catch (Exception ex)
            {
                Logger.LogError($"ExecutePlateCommand failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// HOLE COMMAND: Create hole on top face
        /// Format: "hole <diameter>"
        /// Example: "hole 10"
        /// </summary>
        private CommandResult ExecuteHoleCommand(double[] parameters)
        {
            try
            {
                Logger.Log("\n--- HOLE COMMAND ---");

                if (parameters.Length < 1)
                    throw new ArgumentException("Hole command requires 1 parameter: diameter");

                double diameter = parameters[0];

                if (diameter <= 0)
                    throw new ArgumentException("Hole diameter must be positive");

                Logger.Log($"Hole diameter: {diameter}");

                // Create hole
                Feature holeFeature = _cadOps.CreateHole(diameter);
                Logger.LogSuccess($"Hole created: {holeFeature.Name}");

                _lastOperationParams.Clear();
                _lastOperationParams["diameter"] = diameter;

                return new CommandResult
                {
                    Success = true,
                    Message = $"Hole created: diameter={diameter}mm",
                    OperationType = "Hole",
                    FeatureName = holeFeature.Name,
                    Parameters = new Dictionary<string, object>
                    {
                        { "diameter", diameter }
                    }
                };
            }
            catch (Exception ex)
            {
                Logger.LogError($"ExecuteHoleCommand failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// RECTANGLE COMMAND: Create sketch rectangle only
        /// Format: "rectangle <length> <width>"
        /// Example: "rectangle 100 50"
        /// </summary>
        private CommandResult ExecuteRectangleCommand(double[] parameters)
        {
            try
            {
                Logger.Log("\n--- RECTANGLE COMMAND ---");

                if (parameters.Length < 2)
                    throw new ArgumentException("Rectangle command requires 2 parameters: length, width");

                double length = parameters[0];
                double width = parameters[1];

                if (length <= 0 || width <= 0)
                    throw new ArgumentException("Rectangle dimensions must be positive");

                Logger.Log($"Rectangle dimensions: length={length}, width={width}");

                Sketch rectSketch = _cadOps.CreateSketchRectangle(length, width);
                Logger.LogSuccess($"Rectangle sketch created: {rectSketch.Name}");

                _lastOperationParams.Clear();
                _lastOperationParams["length"] = length;
                _lastOperationParams["width"] = width;

                return new CommandResult
                {
                    Success = true,
                    Message = $"Rectangle sketch created: {length} x {width}mm",
                    OperationType = "Rectangle",
                    SketchName = rectSketch.Name,
                    Parameters = new Dictionary<string, object>
                    {
                        { "length", length },
                        { "width", width }
                    }
                };
            }
            catch (Exception ex)
            {
                Logger.LogError($"ExecuteRectangleCommand failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// EXTRUDE COMMAND: Extrude current sketch
        /// Format: "extrude <height>"
        /// Example: "extrude 10"
        /// </summary>
        private CommandResult ExecuteExtrudeCommand(double[] parameters)
        {
            try
            {
                Logger.Log("\n--- EXTRUDE COMMAND ---");

                if (parameters.Length < 1)
                    throw new ArgumentException("Extrude command requires 1 parameter: height");

                double height = parameters[0];

                if (height <= 0)
                    throw new ArgumentException("Extrude height must be positive");

                Logger.Log($"Extrude height: {height}");

                Feature extrudeFeature = _cadOps.ExtrudeBody(height);
                Logger.LogSuccess($"Body extruded: {extrudeFeature.Name}");

                _lastOperationParams.Clear();
                _lastOperationParams["height"] = height;

                return new CommandResult
                {
                    Success = true,
                    Message = $"Body extruded: height={height}mm",
                    OperationType = "Extrude",
                    FeatureName = extrudeFeature.Name,
                    Parameters = new Dictionary<string, object>
                    {
                        { "height", height }
                    }
                };
            }
            catch (Exception ex)
            {
                Logger.LogError($"ExecuteExtrudeCommand failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // HELPER FUNCTIONS
        // ============================================================

        /// <summary>
        /// Extract numeric parameters from string array
        /// </summary>
        private double[] ExtractParameters(string[] stringParams)
        {
            try
            {
                List<double> parameters = new List<double>();

                foreach (string param in stringParams)
                {
                    if (double.TryParse(param, out double value))
                    {
                        parameters.Add(value);
                    }
                    else
                    {
                        Logger.LogWarning($"Could not parse parameter: {param}");
                    }
                }

                return parameters.ToArray();
            }
            catch (Exception ex)
            {
                Logger.LogError($"ExtractParameters failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Get last operation result
        /// </summary>
        public Dictionary<string, double> GetLastOperationParams()
        {
            return new Dictionary<string, double>(_lastOperationParams);
        }
    }

    // ============================================================
    // COMMAND RESULT CLASS
    // ============================================================

    /// <summary>
    /// Result object for command execution
    /// </summary>
    public class CommandResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string OperationType { get; set; }
        public string SketchName { get; set; }
        public string FeatureName { get; set; }
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

        public override string ToString()
        {
            if (Success)
            {
                return $"✓ {OperationType}: {Message}";
            }
            else
            {
                return $"✗ Error: {Message}";
            }
        }
    }
}
