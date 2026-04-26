using System;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Phase2_Sketching
{
    public class SketchLines
    {
        private readonly Session _session;
        private readonly UFSession _uf;

        public SketchLines()
        {
            _session = Session.GetSession();
            _uf = UFSession.GetUFSession();
        }

        public Line DrawLine(double x1, double y1, double x2, double y2)
        {
            try
            {
                UFCurve.Line lineData = new UFCurve.Line();
                lineData.start_point = new double[] { x1, y1, 0 };
                lineData.end_point   = new double[] { x2, y2, 0 };

                Tag lineTag;
                _uf.Curve.CreateLine(ref lineData, out lineTag);

                NXObject obj = (NXObject)_session.GetObjectManager().GetTaggedObject(lineTag);
                Core.Logger.LogSuccess($"Line drawn: ({x1},{y1}) to ({x2},{y2})");
                return obj as Line;
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("DrawLine failed: " + ex.Message);
                throw;
            }
        }

        public void DrawRectangle(double x, double y, double width, double height)
        {
            try
            {
                DrawLine(x,         y,          x + width, y         );
                DrawLine(x + width, y,          x + width, y + height);
                DrawLine(x + width, y + height, x,         y + height);
                DrawLine(x,         y + height, x,         y         );
                Core.Logger.LogSuccess($"Rectangle drawn: origin({x},{y}) size({width}x{height})");
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("DrawRectangle failed: " + ex.Message);
                throw;
            }
        }
    }
}
