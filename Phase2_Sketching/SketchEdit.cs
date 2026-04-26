using System;
using NXOpen;

namespace NXCadAgent.Phase2_Sketching
{
    public class SketchEdit
    {
        private readonly Session _session;

        public SketchEdit() { _session = Session.GetSession(); }

        /// <summary>Quick trim a curve</summary>
        public void TrimCurve(Curve curveToTrim)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchQuickTrimBuilder b = workPart.Sketches.CreateQuickTrimBuilder();
                b.TrimmedCurves.Add(curveToTrim);
                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess("Curve trimmed.");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("TrimCurve failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>Quick extend a curve to boundary</summary>
        public void ExtendCurve(Curve curveToExtend, Curve boundary)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchQuickExtendBuilder b = workPart.Sketches.CreateQuickExtendBuilder();
                b.ExtendedCurves.Add(curveToExtend);
                b.BoundaryObjects.Add(boundary);
                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess("Curve extended.");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("ExtendCurve failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>Add fillet (corner) between two curves</summary>
        public void AddFillet(Curve curve1, Curve curve2)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchCornerBuilder b = workPart.Sketches.CreateCornerBuilder();
                b.Curves.Add(curve1);
                b.Curves.Add(curve2);
                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess("Fillet added.");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("AddFillet failed: " + ex.Message);
                throw;
            }
        }

        /// <summary>Add chamfer between two curves</summary>
        public void AddChamfer(Curve curve1, Curve curve2, double distance)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchChamferBuilder b = workPart.Sketches.CreateSketchChamferBuilder();
                b.Distance1.RightHandSide = distance.ToString();
                b.Distance2.RightHandSide = distance.ToString();
                b.CurvesToChamfer.Add(curve1);
                b.CurvesToChamfer.Add(curve2);
                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess($"Chamfer added: {distance}mm");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("AddChamfer failed: " + ex.Message);
                throw;
            }
        }
    }
}
