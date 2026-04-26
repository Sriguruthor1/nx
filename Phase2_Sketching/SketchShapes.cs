using System;
using NXOpen;

namespace NXCadAgent.Phase2_Sketching
{
    public class SketchShapes
    {
        private readonly Session _session;

        public SketchShapes() { _session = Session.GetSession(); }

        /// <summary>Draw an ellipse in active sketch</summary>
        public void DrawEllipse(double centerX, double centerY, double majorRadius, double minorRadius, double rotationDeg = 0)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchEllipseBuilder b = workPart.Sketches.CreateSketchEllipseBuilder(null);

                b.CenterPoint.SetCoordinates(new Point3d(centerX, centerY, 0));
                b.MajorRadius.RightHandSide = majorRadius.ToString();
                b.MinorRadius.RightHandSide = minorRadius.ToString();
                b.RotationAngle.RightHandSide = rotationDeg.ToString();

                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess($"Ellipse drawn: center({centerX},{centerY}) major={majorRadius} minor={minorRadius}");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("DrawEllipse failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>Draw a polygon in active sketch</summary>
        public void DrawPolygon(double centerX, double centerY, int sides, double size)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchPolygonBuilder b = workPart.Sketches.CreateSketchPolygonBuilder(null);

                b.CenterPoint.SetCoordinates(new Point3d(centerX, centerY, 0));
                b.NumberOfSides = sides;
                b.Size = SketchPolygonBuilder.SizeType.InscribedRadius;
                b.RadiusDimension.RightHandSide = size.ToString();

                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess($"Polygon drawn: center({centerX},{centerY}) sides={sides} size={size}");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("DrawPolygon failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>Draw a point in active sketch</summary>
        public Point DrawPoint(double x, double y)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                Point pt = workPart.Points.CreatePoint(new Point3d(x, y, 0));
                Core.Logger.LogSuccess($"Point drawn: ({x},{y})");
                return pt;
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("DrawPoint failed: " + ex.Message);
                throw;
            }
        }
    }
}
