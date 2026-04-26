using System;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Phase2_Sketching
{
    public class SketchArcs
    {
        private readonly Session _session;
        private readonly UFSession _uf;

        public SketchArcs()
        {
            _session = Session.GetSession();
            _uf = UFSession.GetUFSession();
        }

        public Arc DrawCircle(double centerX, double centerY, double radius)
        {
            try
            {
                UFCurve.Arc arcData = new UFCurve.Arc();
                arcData.start_angle = 0;
                arcData.end_angle   = 2 * Math.PI;
                arcData.radius      = radius;
                arcData.arc_center  = new double[] { centerX, centerY, 0 };
                arcData.matrix_tag  = Tag.Null;

                Tag arcTag;
                _uf.Curve.CreateArc(ref arcData, out arcTag);

                Arc arc = (Arc)_session.GetObjectManager().GetTaggedObject(arcTag);
                Core.Logger.LogSuccess($"Circle drawn: center({centerX},{centerY}) R={radius}");
                return arc;
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("DrawCircle failed: " + ex.Message);
                throw;
            }
        }

        public Arc DrawArc(double centerX, double centerY, double radius, double startAngleDeg, double endAngleDeg)
        {
            try
            {
                UFCurve.Arc arcData = new UFCurve.Arc();
                arcData.start_angle = startAngleDeg * Math.PI / 180.0;
                arcData.end_angle   = endAngleDeg   * Math.PI / 180.0;
                arcData.radius      = radius;
                arcData.arc_center  = new double[] { centerX, centerY, 0 };
                arcData.matrix_tag  = Tag.Null;

                Tag arcTag;
                _uf.Curve.CreateArc(ref arcData, out arcTag);

                Arc arc = (Arc)_session.GetObjectManager().GetTaggedObject(arcTag);
                Core.Logger.LogSuccess($"Arc drawn: center({centerX},{centerY}) R={radius} {startAngleDeg} to {endAngleDeg} deg");
                return arc;
            }
            catch (Exception ex)
            {
                Core.Logger.LogError("DrawArc failed: " + ex.Message);
                throw;
            }
        }
    }
}
