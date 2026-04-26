using System;
using NXOpen;

namespace NXCadAgent.Phase2_Sketching
{
    public class SketchConstraints
    {
        private readonly Session _session;

        public SketchConstraints() { _session = Session.GetSession(); }

        public void AddHorizontal(NXObject obj)              => Apply(SketchConstraintBuilder.Constraint.Horizontal,    obj, null);
        public void AddVertical(NXObject obj)                => Apply(SketchConstraintBuilder.Constraint.Vertical,      obj, null);
        public void AddFixed(NXObject obj)                   => Apply(SketchConstraintBuilder.Constraint.Fixed,         obj, null);
        public void AddParallel(NXObject a, NXObject b)      => Apply(SketchConstraintBuilder.Constraint.Parallel,      a,   b);
        public void AddPerpendicular(NXObject a, NXObject b) => Apply(SketchConstraintBuilder.Constraint.Perpendicular, a,   b);
        public void AddCoincident(NXObject a, NXObject b)    => Apply(SketchConstraintBuilder.Constraint.Coincident,    a,   b);
        public void AddConcentric(NXObject a, NXObject b)    => Apply(SketchConstraintBuilder.Constraint.Concentric,    a,   b);
        public void AddEqualLength(NXObject a, NXObject b)   => Apply(SketchConstraintBuilder.Constraint.EqualLength,   a,   b);
        public void AddEqualRadius(NXObject a, NXObject b)   => Apply(SketchConstraintBuilder.Constraint.EqualRadius,   a,   b);
        public void AddTangent(NXObject a, NXObject b)       => Apply(SketchConstraintBuilder.Constraint.Tangent,       a,   b);

        private void Apply(SketchConstraintBuilder.Constraint type, NXObject obj1, NXObject obj2)
        {
            string name = type.ToString();
            try
            {
                Part workPart = _session.Parts.Work;
                SketchConstraintBuilder builder = workPart.Sketches.CreateConstraintBuilder();
                builder.ConstraintType = type;
                builder.GeometryToConstrain.Add(obj1);
                if (obj2 != null)
                    builder.GeometryToConstrainTo.SetValue(obj2, null, new Point3d(0, 0, 0));
                builder.Commit();
                builder.Destroy();
                Core.Logger.LogSuccess(name + " constraint added.");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("Add" + name + " failed: " + ex.Message);
                throw;
            }
        }
    }
}
