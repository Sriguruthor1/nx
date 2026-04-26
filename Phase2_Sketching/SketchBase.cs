using System;
using NXOpen;
using NXOpen.Features;

namespace NXCadAgent.Phase2_Sketching
{
    public class SketchBase
    {
        private readonly Session _session;
        private Sketch _activeSketch;

        public SketchBase() { _session = Session.GetSession(); }

        public enum SketchPlane { XY, XZ, YZ }

        public Sketch CreateSketch(SketchPlane plane)
        {
            try
            {
                Part workPart = _session.Parts.Work;
                SketchInPlaceBuilder builder = workPart.Sketches.CreateNewSketchInPlaceBuilder(null);

                Plane datumPlane = GetDatumPlane(plane.ToString()) as Plane;
                if (datumPlane != null)
                    builder.PlaneReference = datumPlane;

                NXObject sketchObj = builder.Commit();
                builder.Destroy();

                _activeSketch = sketchObj as Sketch;
                _activeSketch.Activate(Sketch.ViewReorient.True);

                Core.Logger.LogSuccess("Sketch created on " + plane + " plane.");
                return _activeSketch;
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("CreateSketch failed: " + ex.Message);
                throw;
            }
        }

        public void FinishSketch()
        {
            try
            {
                if (_activeSketch != null)
                {
                    _activeSketch.Deactivate(Sketch.ViewReorient.True, Sketch.UpdateLevel.Model);
                    Core.Logger.LogSuccess("Sketch finished.");
                }
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("FinishSketch failed: " + ex.Message);
                throw;
            }
        }

        public Sketch GetActiveSketch() => _activeSketch;

        private NXObject GetDatumPlane(string planeName)
        {
            Part workPart = _session.Parts.Work;
            foreach (NXObject obj in workPart.Datums)
            {
                DatumPlane dp = obj as DatumPlane;
                if (dp != null && dp.Name.Contains(planeName))
                    return dp;
            }
            return null;
        }
    }
}
