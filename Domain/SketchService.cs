using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.UF;
using NXCadAgent.Core;
using NXCadAgent.Infrastructure;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain Service: Sketch Operations
    /// STRICT WORKFLOW for CreateSketchRectangle
    /// FIX: Now uses CADStateManager for state tracking
    /// </summary>
    public class SketchService
    {
        private readonly NXWrapper _nx;
        private readonly CADStateManager _state;

        public SketchService()
        {
            _nx = new NXWrapper();
            _state = CADStateManager.Instance;
        }

        /// <summary>
        /// CreateSketchRectangle - STRICT WORKFLOW:
        /// 1. Set work plane (XY)
        /// 2. Create sketch
        /// 3. Activate sketch
        /// 4. Create rectangle (4 lines)
        /// 5. Apply constraints
        /// 6. Finish sketch
        /// </summary>
        public Sketch CreateSketchRectangle(double length, double width)
        {
            try
            {
                Logger.Log("--- CreateSketchRectangle ---");
                Logger.Log($"Dimensions: {length} x {width}");

                // STEP 1: Set work plane (XY)
                Logger.Log("[1/6] Setting work plane to XY...");
                Plane xyPlane = _nx.GetXYPlane();
                Logger.LogSuccess("Work plane set");

                // STEP 2: Create sketch
                Logger.Log("[2/6] Creating sketch...");
                Sketch sketch = _nx.CreateSketch(xyPlane);
                Logger.LogSuccess("Sketch created");

                // STEP 3: Activate sketch
                Logger.Log("[3/6] Activating sketch...");
                _nx.ActivateSketch(sketch);
                Logger.LogSuccess("Sketch activated");

                // STEP 4: Create rectangle (4 lines)
                Logger.Log("[4/6] Creating rectangle geometry...");
                List<Tag> lines = _nx.CreateRectangleLines(sketch, length, width);
                Logger.LogSuccess($"Rectangle created: {lines.Count} lines");

                // STEP 5: Apply constraints
                Logger.Log("[5/6] Applying constraints...");
                _nx.ApplyRectangleConstraints(lines);
                Logger.LogSuccess("Constraints applied");

                // STEP 6: Finish sketch
                Logger.Log("[6/6] Finishing sketch...");
                _nx.FinishSketch(sketch);
                Logger.LogSuccess("Sketch finished");

                // Refresh display
                _nx.RefreshDisplay();

                // FIX: Update state with current sketch
                _state.CurrentSketch = sketch;

                Logger.LogSuccess("Rectangle sketch completed!");
                return sketch;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateSketchRectangle failed: {ex.Message}");
                throw;
            }
        }
    }
}
