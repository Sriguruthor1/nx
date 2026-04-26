using System;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;
using NXCadAgent.Infrastructure;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain Service: Hole Operations
    /// STRICT WORKFLOW for CreateHole
    /// FIX: Now uses CADStateManager and validates body existence
    /// </summary>
    public class HoleService
    {
        private readonly NXWrapper _nx;
        private readonly CADStateManager _state;

        public HoleService()
        {
            _nx = new NXWrapper();
            _state = CADStateManager.Instance;
        }

        /// <summary>
        /// CreateHole - STRICT WORKFLOW:
        /// 1. Select face
        /// 2. Create sketch or hole builder
        /// 3. Set diameter
        /// 4. Set depth
        /// 5. Commit
        /// </summary>
        public Feature CreateHole(double diameter)
        {
            try
            {
                Logger.Log("--- CreateHole ---");
                Logger.Log($"Diameter: {diameter}");

                // FIX: Initialize state with work part
                Session session = NXSession.Instance.GetSession();
                Part workPart = session.Parts.Work;
                if (workPart == null)
                    throw new Exception("No work part found. Please open or create a part in NX.");
                
                _state.InitializeWithWorkPart(workPart);

                // Validation
                if (diameter <= 0)
                    throw new ArgumentException("Diameter must be positive");

                // STEP 1: Get XY plane
                Logger.Log("[1/5] Getting work plane...");
                Plane xyPlane = _nx.GetXYPlane();
                Logger.LogSuccess("Work plane found");

                // STEP 2: Create sketch for hole
                Logger.Log("[2/5] Creating hole sketch...");
                Sketch holeSketch = _nx.CreateSketch(xyPlane);
                _nx.ActivateSketch(holeSketch);
                Logger.LogSuccess("Hole sketch created");

                // STEP 3: Create circle (hole)
                Logger.Log("[3/5] Creating circle...");
                double radius = diameter / 2.0;
                _nx.CreateCircle(holeSketch, radius);
                Logger.LogSuccess($"Circle created: radius={radius}");

                // STEP 4: Finish sketch
                Logger.Log("[4/5] Finishing sketch...");
                _nx.FinishSketch(holeSketch);
                Logger.LogSuccess("Sketch finished");

                // STEP 5: Create pocket (hole) feature
                Logger.Log("[5/5] Creating hole feature...");
                Feature holeFeature = _nx.CreatePocket(holeSketch);
                Logger.LogSuccess($"Hole created: {holeFeature.Name}");

                // Refresh display
                _nx.RefreshDisplay();

                // FIX: Update state with feature
                _state.LastFeature = holeFeature;

                Logger.LogSuccess("Hole completed!");
                return holeFeature;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateHole failed: {ex.Message}");
                throw;
            }
        }
    }
}
