using System;
using System.Text.RegularExpressions;

namespace NXCadAgent.Core
{
    public class AICommandParser
    {
        private static readonly Regex NumberRegex = new Regex(@"-?\d+(?:\.\d+)?", RegexOptions.Compiled);
        private static readonly Regex SizePattern = new Regex(@"(?<w>-?\d+(?:\.\d+)?)\s*(?:x|by|×)\s*(?<h>-?\d+(?:\.\d+)?)", RegexOptions.Compiled);
        private static readonly Regex CenterPattern = new Regex(@"(?:center|at)\s*\(?\s*(?<x>-?\d+(?:\.\d+)?)\s*[, ]\s*(?<y>-?\d+(?:\.\d+)?)", RegexOptions.Compiled);
        private static readonly Regex LinePattern = new Regex(@"(?:from|start)?\s*\(?\s*(?<x1>-?\d+(?:\.\d+)?)\s*[, ]\s*(?<y1>-?\d+(?:\.\d+)?)\s*\)?\s*(?:to|end)\s*\(?\s*(?<x2>-?\d+(?:\.\d+)?)\s*[, ]\s*(?<y2>-?\d+(?:\.\d+)?)", RegexOptions.Compiled);
        private static readonly Regex CoordinatePattern = new Regex(@"\(?\s*(?<x>-?\d+(?:\.\d+)?)\s*[, ]\s*(?<y>-?\d+(?:\.\d+)?)\s*\)?", RegexOptions.Compiled);

        public AICommand ParseCommand(string userInput)
        {
            if (string.IsNullOrWhiteSpace(userInput))
                return null;

            string text = userInput.Trim().ToLowerInvariant();

            // Check for finish/exit commands
            if (text.Contains("finish") || text.Contains("exit") || text.Contains("done") || text.Contains("complete"))
            {
                return new AICommand { CommandType = AICommandType.FinishSketch };
            }

            // Check for constraint commands
            if (text.Contains("constraint") || text.Contains("add constraint"))
            {
                return ParseConstraintCommand(text);
            }

            // Check for dimension commands
            if (text.Contains("dimension") || text.Contains("add dimension"))
            {
                return ParseDimensionCommand(text);
            }

            // Check for line commands
            if (text.Contains("line"))
            {
                return ParseLineCommand(text);
            }

            // Check for arc commands (but not circle)
            if ((text.Contains("arc") || text.Contains("arc")) && !text.Contains("circle"))
            {
                return ParseArcCommand(text);
            }

            // Circle (full arc)
            if (text.Contains("circle"))
            {
                if (text.Contains("sketch") || text.Contains("draw") || text.Contains("create"))
                {
                    return ParseCircleCommand(text);
                }
            }

            // Rectangle
            if (text.Contains("rectangle") || text.Contains("rect"))
            {
                if (text.Contains("sketch") || text.Contains("draw") || text.Contains("create"))
                {
                    return ParseRectangleCommand(text);
                }
            }

            // Create sketch
            if (text.Contains("create sketch") || text.Contains("new sketch") || text.Contains("start sketch"))
            {
                var cmd = new AICommand { CommandType = AICommandType.CreateSketch };
                cmd.Plane = ParsePlane(text);
                return cmd;
            }

            return null;
        }

        private AICommand ParseCircleCommand(string text)
        {
            var command = new AICommand { CommandType = AICommandType.SketchCircle };
            command.Plane = ParsePlane(text);
            command.Radius = ExtractNumber(text, "radius", 25);
            (command.CenterX, command.CenterY) = ExtractCenter(text);
            return command;
        }

        private AICommand ParseRectangleCommand(string text)
        {
            var command = new AICommand { CommandType = AICommandType.SketchRectangle };
            command.Plane = ParsePlane(text);
            command.Width = ExtractNumber(text, "width", -1);
            command.Height = ExtractNumber(text, "height", -1);

            if (command.Width <= 0 || command.Height <= 0)
            {
                var match = SizePattern.Match(text);
                if (match.Success)
                {
                    command.Width = ParseDouble(match.Groups["w"].Value, 100);
                    command.Height = ParseDouble(match.Groups["h"].Value, 50);
                }
            }

            if (command.Width <= 0) command.Width = 100;
            if (command.Height <= 0) command.Height = 50;
            return command;
        }

        private AICommand ParseLineCommand(string text)
        {
            var command = new AICommand { CommandType = AICommandType.SketchLine };
            command.Plane = ParsePlane(text);

            var match = LinePattern.Match(text);
            if (match.Success)
            {
                command.X1 = ParseDouble(match.Groups["x1"].Value, 0);
                command.Y1 = ParseDouble(match.Groups["y1"].Value, 0);
                command.X2 = ParseDouble(match.Groups["x2"].Value, 50);
                command.Y2 = ParseDouble(match.Groups["y2"].Value, 50);
            }
            else
            {
                command.X1 = ExtractNumber(text, "x1", 0);
                command.Y1 = ExtractNumber(text, "y1", 0);
                command.X2 = ExtractNumber(text, "x2", 50);
                command.Y2 = ExtractNumber(text, "y2", 50);
            }

            return command;
        }

        private AICommand ParseArcCommand(string text)
        {
            var command = new AICommand { CommandType = AICommandType.SketchArc };
            command.Plane = ParsePlane(text);
            
            command.ArcRadius = ExtractNumber(text, "radius", 30);
            (command.CenterX, command.CenterY) = ExtractCenter(text);
            
            command.ArcStartAngle = ExtractNumber(text, "start angle", 0);
            command.ArcEndAngle = ExtractNumber(text, "end angle", Math.PI);

            return command;
        }

        private AICommand ParseConstraintCommand(string text)
        {
            var command = new AICommand { CommandType = AICommandType.AddConstraint };

            if (text.Contains("fixed"))
                command.Constraint = ConstraintType.Fixed;
            else if (text.Contains("horizontal"))
                command.Constraint = ConstraintType.Horizontal;
            else if (text.Contains("vertical"))
                command.Constraint = ConstraintType.Vertical;
            else if (text.Contains("parallel"))
                command.Constraint = ConstraintType.Parallel;
            else if (text.Contains("perpendicular"))
                command.Constraint = ConstraintType.Perpendicular;
            else if (text.Contains("coincident"))
                command.Constraint = ConstraintType.Coincident;
            else if (text.Contains("concentric"))
                command.Constraint = ConstraintType.Concentric;
            else if (text.Contains("tangent"))
                command.Constraint = ConstraintType.Tangent;
            else if (text.Contains("equal length"))
                command.Constraint = ConstraintType.EqualLength;
            else if (text.Contains("equal radius"))
                command.Constraint = ConstraintType.EqualRadius;
            else
                command.Constraint = ConstraintType.Fixed;

            command.GeometryIndex1 = (int)ExtractNumber(text, "geometry", 0);
            command.GeometryIndex2 = (int)ExtractNumber(text, "to", -1);

            return command;
        }

        private AICommand ParseDimensionCommand(string text)
        {
            var command = new AICommand { CommandType = AICommandType.AddDimension };

            if (text.Contains("radial") || text.Contains("radius"))
                command.DimensionType = DimensionType.Radial;
            else if (text.Contains("diameter"))
                command.DimensionType = DimensionType.Diameter;
            else if (text.Contains("angle"))
                command.DimensionType = DimensionType.Angle;
            else
                command.DimensionType = DimensionType.Linear;

            command.DimensionValue = ExtractNumber(text, "value", 50);
            command.DimensionX = ExtractNumber(text, "x", 0);
            command.DimensionY = ExtractNumber(text, "y", 0);
            command.GeometryIndex1 = (int)ExtractNumber(text, "geometry", 0);

            return command;
        }

        private SketchPlane ParsePlane(string text)
        {
            if (text.Contains("xz")) return SketchPlane.XZ;
            if (text.Contains("yz")) return SketchPlane.YZ;
            return SketchPlane.XY;
        }

        private (double x, double y) ExtractCenter(string text)
        {
            var match = CenterPattern.Match(text);
            if (match.Success)
            {
                double x = ParseDouble(match.Groups["x"].Value, 0);
                double y = ParseDouble(match.Groups["y"].Value, 0);
                return (x, y);
            }

            double ifx = ExtractNumber(text, "center x", 0);
            double ify = ExtractNumber(text, "center y", 0);
            return (ifx, ify);
        }

        private double ExtractNumber(string text, string keyword, double defaultValue)
        {
            int index = text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                return defaultValue;

            string after = text.Substring(index + keyword.Length);
            var match = NumberRegex.Match(after);
            if (match.Success)
                return ParseDouble(match.Value, defaultValue);

            return defaultValue;
        }

        private double ParseDouble(string text, double fallback)
        {
            return double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : fallback;
        }
    }
}
