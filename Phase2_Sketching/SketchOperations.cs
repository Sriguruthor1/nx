using System;
using NXOpen;

namespace NXCadAgent.Phase2_Sketching
{
    public class SketchOperations
    {
        private readonly Session _session;

        public SketchOperations() { _session = Session.GetSession(); }

        public void MirrorCurves(NXObject[] curves, Line mirrorLine)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchMirrorPatternBuilder b = workPart.Sketches.CreateSketchMirrorPatternBuilder(null);
                b.DirectionObject.SetValue(mirrorLine, null, new Point3d(0, 0, 0));

                Section sec = b.Section;
                CurveDumbRule rule = workPart.ScRuleFactory.CreateRuleCurveDumb(
                    System.Array.ConvertAll(curves, c => (Curve)c));
                sec.AddToSection(new SelectionIntentRule[] { rule }, null, null, null,
                    new Point3d(0, 0, 0), Section.Mode.Create, false);

                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess("Mirror applied to " + curves.Length + " curves.");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("MirrorCurves failed: " + ex.Message);
                throw;
            }
        }

        public void OffsetCurve(Curve curve, double distance)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchOffsetBuilder b = workPart.Sketches.CreateSketchOffsetBuilder(null);
                b.Distance.Value = distance;

                Section sec = b.CreateSection();
                CurveDumbRule rule = workPart.ScRuleFactory.CreateRuleCurveDumb(new Curve[] { curve });
                sec.AddToSection(new SelectionIntentRule[] { rule }, null, null, null,
                    new Point3d(0, 0, 0), Section.Mode.Create, false);

                b.Commit();
                b.Destroy();
                Core.Logger.LogSuccess($"Offset curve: {distance}mm");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("OffsetCurve failed: " + ex.Message);
                throw;
            }
        }
    }
}
