using System;
using NXOpen;
using NXCadAgent.Core;

namespace NXCadAgent.Phase1_NXLaunch
{
    /// <summary>
    /// Phase 1: NX Launch and File Setup
    /// </summary>
    public class SessionManager
    {
        private readonly PartManager _partManager;
        private readonly WorkPlaneHelper _workPlaneHelper;

        public SessionManager()
        {
            _partManager     = new PartManager();
            _workPlaneHelper = new WorkPlaneHelper();
        }

        /// <summary>
        /// Initialize NX session and create a new part in Modeling mode
        /// </summary>
        /// <param name="partName">Name of the part</param>
        /// <param name="outputDir">Output directory</param>
        /// <param name="plane">Work plane (XY/XZ/YZ)</param>
        /// <param name="units">0=Inches, 1=Millimeters</param>
        public Part InitializeSession(string partName, string outputDir, WorkPlaneHelper.Plane plane, int units = 1)
        {
            try
            {
                Logger.Log("=== Phase 1: NX Launch & File Setup ===");

                // Step 1: Auto-launch NX if not running
                if (!NXLauncher.IsNXRunning())
                {
                    Logger.Log("NX not running. Launching NX 2206...");
                    NXLauncher.Run();
                }
                Logger.LogSuccess("NX Session connected.");

                // Step 2: Create new part
                Part workPart = _partManager.CreateNewPart(partName, outputDir, units);
                Logger.LogSuccess("Part created: " + partName + ".prt");

                // Step 3: Set to Modeling mode
                _workPlaneHelper.SetModelingMode();
                Logger.LogSuccess("Modeling mode activated.");

                // Step 4: Set work plane
                _workPlaneHelper.SetWorkPlane(plane);
                Logger.LogSuccess("Work plane set to: " + plane.ToString());

                // Step 5: Save part
                _partManager.SavePart();
                Logger.LogSuccess("Part saved.");

                Logger.Log("=== Phase 1 Complete ===");
                return workPart;
            }
            catch (Exception ex)
            {
                Logger.LogError("Phase 1 failed: " + ex.Message);
                throw;
            }
        }
    }
}
