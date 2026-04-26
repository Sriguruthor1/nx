using System;
using NXOpen;

namespace NXCadAgent.Phase2_Sketching
{
    public class SketchDimensions
    {
        private readonly Session _session;

        public SketchDimensions() { _session = Session.GetSession(); }

        /// <summary>Add linear dimension to a line</summary>
        public void AddLinearDimension(Line line, double textX, double textY)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchLinearDimensionBuilder b = workPart.Sketches.CreateLinearDimensionBuilder(null);
                b.FirstAssociativity.SetValue(line,  workPart.ModelingViews.WorkView, line.StartPoint);
                b.SecondAssociativity.SetValue(line, workPart.ModelingViews.WorkView, line.EndPoint);
                b.Origin.OriginPoint = new Point3d(textX, textY, 0);
                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess("Linear dimension added.");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("AddLinearDimension failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>Add radial dimension to a circle/arc</summary>
        public void AddRadialDimension(Arc arc, double textX, double textY)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchRadialDimensionBuilder b = workPart.Sketches.CreateRadialDimensionBuilder(null);
                b.FirstAssociativity.SetValue(arc, workPart.ModelingViews.WorkView, arc.CenterPoint);
                b.Origin.OriginPoint = new Point3d(textX, textY, 0);
                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess("Radial dimension added.");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("AddRadialDimension failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>Add angular dimension between two lines</summary>
        public void AddAngularDimension(Line line1, Line line2, double textX, double textY)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchAngularDimensionBuilder b = workPart.Sketches.CreateAngularDimensionBuilder(null);
                b.FirstAssociativity.SetValue(line1,  workPart.ModelingViews.WorkView, line1.StartPoint);
                b.SecondAssociativity.SetValue(line2, workPart.ModelingViews.WorkView, line2.StartPoint);
                b.Origin.OriginPoint = new Point3d(textX, textY, 0);
                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess("Angular dimension added.");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("AddAngularDimension failed: " + ex.Message);
                throw;
            }
        }
    }
}
