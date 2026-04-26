using System;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Core
{
    public class Phase2SketchService
    {
        private readonly Session _session;
        private readonly UFSession _uf;

        public Phase2SketchService()
        {
            _session = NXSession.Instance.GetSession();
            _uf = NXSession.Instance.GetUFSession();
        }

        private Part WorkPart => _session.Parts.Work;

        public Sketch CreateSketch(SketchPlane plane)
        {
            try
            {
                var builder = WorkPart.Sketches.CreateNewSketchInPlaceBuilder(null);
                Plane sketchPlane = FindDatumPlane(plane);
                if (sketchPlane == null)
                    throw new Exception("Cannot find datum plane for sketch. Make sure XY, XZ or YZ plane exists.");

                builder.PlaneReference = sketchPlane;
                Sketch sketch = (Sketch)builder.Commit();
                builder.Destroy();
                sketch.Activate(Sketch.ViewReorient.True);

                string name = string.Empty;
                Tag skObj;
                _uf.Sket.InitializeSketch(ref name, out skObj);

                Logger.LogSuccess($"Sketch created on {plane} plane.");
                return sketch;
            }
            catch (Exception ex)
            {
                Logger.LogError("CreateSketch failed: " + ex.Message);
                throw;
            }
        }

        public Sketch CreateSketchWithCircle(SketchPlane plane, double radius, double centerX, double centerY)
        {
            var sketch = CreateSketch(plane);
            AddCircle(sketch, centerX, centerY, radius);
            FinishSketch(sketch);
            return sketch;
        }

        public Sketch CreateSketchWithRectangle(SketchPlane plane, double width, double height)
        {
            var sketch = CreateSketch(plane);
            AddRectangle(sketch, width, height, -width / 2.0, -height / 2.0);
            FinishSketch(sketch);
            return sketch;
        }

        public void AddCircle(Sketch sketch, double centerX, double centerY, double radius)
        {
            if (sketch == null)
                throw new ArgumentNullException(nameof(sketch));

            try
            {
                Tag matrixTag = CreateIdentityMatrix();
                UFCurve.Arc arcData = new UFCurve.Arc
                {
                    start_angle = 0,
                    end_angle = 2 * Math.PI,
                    radius = radius,
                    arc_center = new double[] { centerX, centerY, 0 },
                    matrix_tag = matrixTag
                };

                Tag arcTag;
                _uf.Curve.CreateArc(ref arcData, out arcTag);
                _uf.Sket.AddObjects(sketch.Tag, 1, new Tag[] { arcTag });
                AddFixedConstraint((Arc)_session.GetObjectManager().GetTaggedObject(arcTag));
                Logger.LogSuccess($"Circle added: radius={radius}, center=({centerX},{centerY}).");
            }
            catch (Exception ex)
            {
                Logger.LogError("AddCircle failed: " + ex.Message);
                throw;
            }
        }

        public void AddRectangle(Sketch sketch, double width, double height, double originX, double originY)
        {
            if (sketch == null)
                throw new ArgumentNullException(nameof(sketch));

            try
            {
                Tag[] lineTags = new Tag[4];
                double x1 = originX;
                double y1 = originY;
                double x2 = originX + width;
                double y2 = originY + height;

                lineTags[0] = CreateLine(x1, y1, x2, y1);
                lineTags[1] = CreateLine(x2, y1, x2, y2);
                lineTags[2] = CreateLine(x2, y2, x1, y2);
                lineTags[3] = CreateLine(x1, y2, x1, y1);

                _uf.Sket.AddObjects(sketch.Tag, lineTags.Length, lineTags);
                AddFixedConstraint((Line)_session.GetObjectManager().GetTaggedObject(lineTags[0]));
                Logger.LogSuccess($"Rectangle added: width={width}, height={height}.\n");
            }
            catch (Exception ex)
            {
                Logger.LogError("AddRectangle failed: " + ex.Message);
                throw;
            }
        }

        public void FinishSketch(Sketch sketch)
        {
            if (sketch == null)
                throw new ArgumentNullException(nameof(sketch));

            try
            {
                _uf.Sket.TerminateSketch();
                sketch.Deactivate(Sketch.ViewReorient.True, Sketch.UpdateLevel.Model);
                Logger.LogSuccess("Sketch finished successfully.");
            }
            catch (Exception ex)
            {
                Logger.LogError("FinishSketch failed: " + ex.Message);
                throw;
            }
        }

        private Plane FindDatumPlane(SketchPlane plane)
        {
            string candidate = plane.ToString();
            foreach (NXObject obj in WorkPart.Planes)
            {
                if (obj is Plane planeObject && planeObject.Name.IndexOf(candidate, StringComparison.OrdinalIgnoreCase) >= 0)
                    return planeObject;
            }
            return null;
        }

        private Tag CreateIdentityMatrix()
        {
            Tag matrixTag;
            _uf.Csys.CreateMatrix(new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 }, out matrixTag);
            return matrixTag;
        }

        private Tag CreateLine(double x1, double y1, double x2, double y2)
        {
            UFCurve.Line lineData = new UFCurve.Line
            {
                start_point = new double[] { x1, y1, 0 },
                end_point = new double[] { x2, y2, 0 }
            };

            Tag lineTag;
            _uf.Curve.CreateLine(ref lineData, out lineTag);
            return lineTag;
        }

        private void AddFixedConstraint(NXObject geometry)
        {
            var builder = WorkPart.Sketches.CreateConstraintBuilder();
            builder.ConstraintType = SketchConstraintBuilder.Constraint.Fixed;
            builder.GeometryToConstrain.Add(geometry);
            builder.Commit();
            builder.Destroy();
        }

        public void AddLine(Sketch sketch, double x1, double y1, double x2, double y2)
        {
            if (sketch == null)
                throw new ArgumentNullException(nameof(sketch));

            try
            {
                Tag lineTag = CreateLine(x1, y1, x2, y2);
                _uf.Sket.AddObjects(sketch.Tag, 1, new Tag[] { lineTag });
                Logger.LogSuccess($"Line added: ({x1},{y1}) to ({x2},{y2})");
            }
            catch (Exception ex)
            {
                Logger.LogError("AddLine failed: " + ex.Message);
                throw;
            }
        }

        public void AddArc(Sketch sketch, double centerX, double centerY, double radius, double startAngle, double endAngle)
        {
            if (sketch == null)
                throw new ArgumentNullException(nameof(sketch));

            try
            {
                Tag matrixTag = CreateIdentityMatrix();
                UFCurve.Arc arcData = new UFCurve.Arc
                {
                    start_angle = startAngle,
                    end_angle = endAngle,
                    radius = radius,
                    arc_center = new double[] { centerX, centerY, 0 },
                    matrix_tag = matrixTag
                };

                Tag arcTag;
                _uf.Curve.CreateArc(ref arcData, out arcTag);
                _uf.Sket.AddObjects(sketch.Tag, 1, new Tag[] { arcTag });
                Logger.LogSuccess($"Arc added: center=({centerX},{centerY}), radius={radius}");
            }
            catch (Exception ex)
            {
                Logger.LogError("AddArc failed: " + ex.Message);
                throw;
            }
        }

        public void ApplyConstraint(Sketch sketch, ConstraintType constraintType, int geometryIndex1, int geometryIndex2 = -1)
        {
            if (sketch == null)
                throw new ArgumentNullException(nameof(sketch));

            try
            {
                var mapping = new System.Collections.Generic.Dictionary<ConstraintType, SketchConstraintBuilder.Constraint>
                {
                    { ConstraintType.Fixed, SketchConstraintBuilder.Constraint.Fixed },
                    { ConstraintType.Horizontal, SketchConstraintBuilder.Constraint.Horizontal },
                    { ConstraintType.Vertical, SketchConstraintBuilder.Constraint.Vertical },
                    { ConstraintType.Parallel, SketchConstraintBuilder.Constraint.Parallel },
                    { ConstraintType.Perpendicular, SketchConstraintBuilder.Constraint.Perpendicular },
                    { ConstraintType.Coincident, SketchConstraintBuilder.Constraint.Coincident },
                    { ConstraintType.Concentric, SketchConstraintBuilder.Constraint.Concentric },
                    { ConstraintType.Tangent, SketchConstraintBuilder.Constraint.Tangent },
                    { ConstraintType.EqualLength, SketchConstraintBuilder.Constraint.EqualLength },
                    { ConstraintType.EqualRadius, SketchConstraintBuilder.Constraint.EqualRadius }
                };

                if (!mapping.TryGetValue(constraintType, out var nxConstraintType))
                    throw new Exception($"Unknown constraint type: {constraintType}");

                var builder = WorkPart.Sketches.CreateConstraintBuilder();
                builder.ConstraintType = nxConstraintType;
                
                NXObject[] geometry = sketch.GetAllGeometry();
                if (geometryIndex1 >= 0 && geometryIndex1 < geometry.Length)
                {
                    builder.GeometryToConstrain.Add(geometry[geometryIndex1]);
                    
                    if (geometryIndex2 >= 0 && geometryIndex2 < geometry.Length)
                    {
                        builder.GeometryToConstrainTo.SetValue(geometry[geometryIndex2], null, new Point3d(0, 0, 0));
                    }
                }

                builder.Commit();
                builder.Destroy();
                Logger.LogSuccess($"Constraint applied: {constraintType}");
            }
            catch (Exception ex)
            {
                Logger.LogError("ApplyConstraint failed: " + ex.Message);
                throw;
            }
        }

        public void AddDimension(Sketch sketch, DimensionType dimensionType, double value, double locationX, double locationY, int geometryIndex = 0)
        {
            if (sketch == null)
                throw new ArgumentNullException(nameof(sketch));

            try
            {
                NXObject[] geometry = sketch.GetAllGeometry();
                if (geometryIndex < 0 || geometryIndex >= geometry.Length)
                    throw new Exception($"Invalid geometry index: {geometryIndex}");

                if (dimensionType == DimensionType.Radial || dimensionType == DimensionType.Diameter)
                {
                    if (geometry[geometryIndex] is Arc arc)
                    {
                        var dimBuilder = WorkPart.Sketches.CreateRadialDimensionBuilder(null);
                        dimBuilder.FirstAssociativity.SetValue(arc, WorkPart.ModelingViews.WorkView, arc.CenterPoint);
                        dimBuilder.Origin.OriginPoint = new Point3d(locationX, locationY, 0);
                        dimBuilder.Commit();
                        dimBuilder.Destroy();
                        Logger.LogSuccess($"Dimension added: {dimensionType} = {value}");
                    }
                }
                else if (dimensionType == DimensionType.Linear)
                {
                    if (geometry[geometryIndex] is Line line)
                    {
                        var dimBuilder = WorkPart.Sketches.CreateLinearDimensionBuilder(null);
                        dimBuilder.FirstAssociativity.SetValue(line, WorkPart.ModelingViews.WorkView, line.StartPoint);
                        dimBuilder.Origin.OriginPoint = new Point3d(locationX, locationY, 0);
                        dimBuilder.Commit();
                        dimBuilder.Destroy();
                        Logger.LogSuccess($"Dimension added: Linear = {value}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("AddDimension failed: " + ex.Message);
                throw;
            }
        }
    }
}
