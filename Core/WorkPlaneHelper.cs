using System;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Core
{
    public class WorkPlaneHelper
    {
        private readonly Session _session;
        private readonly UFSession _ufSession;

        public WorkPlaneHelper()
        {
            _session   = NXSession.Instance.GetSession();
            _ufSession = NXSession.Instance.GetUFSession();
        }

        public enum Plane { XY, XZ, YZ }

        public void SetWorkPlane(Plane plane)
        {
            try
            {
                double[] matrix;
                switch (plane)
                {
                    case Plane.XZ: matrix = new double[6] { 1,0,0, 0,0,1 }; break;
                    case Plane.YZ: matrix = new double[6] { 0,1,0, 0,0,1 }; break;
                    default:       matrix = new double[6] { 1,0,0, 0,1,0 }; break; // XY
                }

                Tag mtxTag, csysTag;
                double[] origin = new double[3] { 0, 0, 0 };
                _ufSession.Csys.CreateMatrix(matrix, out mtxTag);
                _ufSession.Csys.CreateCsys(origin, mtxTag, out csysTag);
                _ufSession.Csys.SetWcs(csysTag);

                Logger.Log("Work plane set to: " + plane.ToString());
            }
            catch (Exception ex)
            {
                Logger.LogError("SetWorkPlane failed: " + ex.Message);
                throw;
            }
        }

        public void SetModelingMode()
        {
            try
            {
                _session.ApplicationSwitchImmediate("UG_APP_MODELING");
                Logger.Log("Application switched to: Modeling");
            }
            catch (Exception ex)
            {
                Logger.LogError("SetModelingMode failed: " + ex.Message);
                throw;
            }
        }

        public void SetDraftingMode()
        {
            try
            {
                _session.ApplicationSwitchImmediate("UG_APP_DRAFTING");
                Logger.Log("Application switched to: Drafting");
            }
            catch (Exception ex)
            {
                Logger.LogError("SetDraftingMode failed: " + ex.Message);
                throw;
            }
        }

        public void SetAssemblyMode()
        {
            try
            {
                _session.ApplicationSwitchImmediate("UG_APP_ASSEMBLIES");
                Logger.Log("Application switched to: Assembly");
            }
            catch (Exception ex)
            {
                Logger.LogError("SetAssemblyMode failed: " + ex.Message);
                throw;
            }
        }
    }
}
