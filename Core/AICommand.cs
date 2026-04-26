using System;
using System.Collections.Generic;

namespace NXCadAgent.Core
{
    public enum AICommandType
    {
        Unknown,
        CreateSketch,
        SketchCircle,
        SketchRectangle,
        SketchLine,
        SketchArc,
        AddConstraint,
        AddDimension,
        FinishSketch
    }

    public enum ConstraintType
    {
        Fixed,
        Horizontal,
        Vertical,
        Parallel,
        Perpendicular,
        Coincident,
        Concentric,
        Tangent,
        EqualLength,
        EqualRadius
    }

    public enum DimensionType
    {
        Linear,
        Radial,
        Diameter,
        Angle
    }

    public enum SketchPlane
    {
        XY,
        XZ,
        YZ
    }

    public class AICommand
    {
        public AICommandType CommandType { get; set; } = AICommandType.Unknown;
        public SketchPlane Plane { get; set; } = SketchPlane.XY;
        public double Radius { get; set; } = 25;
        public double CenterX { get; set; } = 0;
        public double CenterY { get; set; } = 0;
        public double Width { get; set; } = 100;
        public double Height { get; set; } = 50;
        public double X1 { get; set; } = 0;
        public double Y1 { get; set; } = 0;
        public double X2 { get; set; } = 0;
        public double Y2 { get; set; } = 0;
        public double ArcRadius { get; set; } = 30;
        public double ArcStartAngle { get; set; } = 0;
        public double ArcEndAngle { get; set; } = Math.PI;
        public ConstraintType Constraint { get; set; } = ConstraintType.Fixed;
        public DimensionType DimensionType { get; set; } = DimensionType.Linear;
        public double DimensionValue { get; set; } = 50;
        public double DimensionX { get; set; } = 0;
        public double DimensionY { get; set; } = 0;
        public int GeometryIndex1 { get; set; } = 0;
        public int GeometryIndex2 { get; set; } = -1;

        public string GetParametersString()
        {
            return CommandType switch
            {
                AICommandType.SketchCircle => $"plane={Plane}, radius={Radius}, center=({CenterX},{CenterY})",
                AICommandType.SketchRectangle => $"plane={Plane}, width={Width}, height={Height}",
                AICommandType.SketchLine => $"from ({X1},{Y1}) to ({X2},{Y2})",
                AICommandType.SketchArc => $"radius={ArcRadius}, center=({CenterX},{CenterY}), angles=[{ArcStartAngle}, {ArcEndAngle}]",
                AICommandType.AddConstraint => $"type={Constraint}",
                AICommandType.AddDimension => $"type={DimensionType}, value={DimensionValue}",
                AICommandType.CreateSketch => $"plane={Plane}",
                AICommandType.FinishSketch => "Complete and exit sketch",
                _ => "N/A"
            };
        }
    }
}
