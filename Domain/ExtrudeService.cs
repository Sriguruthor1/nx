using System;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;
using NXCadAgent.Infrastructure;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain Service: Extrude Operations
    /// STRICT WORKFLOW for ExtrudeBody
    /// FIX: Now uses CADStateManager and validates sketch state
    /// </summary>
    public class ExtrudeService
    {
        private readonly NXWrapper _nx;
        private readonly CADStateManager _state;

        public ExtrudeService()
        {
            _nx = new NXWrapper();
            _state = CADStateManager.Instance;
        }

        /// <summary>
        /// ExtrudeBody - STRICT WORKFLOW:
        /// 1. Get sketch
        /// 2. Create extrude builder
        /// 3. Set direction
        /// 4. Set limits (height)
        /// 5. Commit feature
        /// </summary>
        public Feature ExtrudeBody(Sketch sketch, double height)
        {
            try
            {
                Logger.Log("--- ExtrudeBody ---");
                Logger.Log($"Height: {height}");

                // STEP 1: Get sketch
                Logger.Log("[1/5] Getting sketch...");
                if (sketch == null)
                    throw new ArgumentException("Sketch cannot be null");
                Logger.LogSuccess($"Sketch: {sketch.Name}");

                // STEP 2: Create extrude builder
                Logger.Log("[2/5] Creating extrude builder...");
                ExtrudeBuilder builder = _nx.CreateExtrudeBuilder(sketch);
                Logger.LogSuccess("Extrude builder created");

                // STEP 3: Set direction
                Logger.Log("[3/5] Setting direction...");
                _nx.SetExtrudeDirection(builder);
                Logger.LogSuccess("Direction set");

                // STEP 4: Set limits (height)
                Logger.Log("[4/5] Setting height limits...");
                _nx.SetExtrudeHeight(builder, height);
                Logger.LogSuccess($"Height set: {height}");

                // STEP 5: Commit feature
                Logger.Log("[5/5] Committing extrude feature...");
                Feature feature = _nx.CommitExtrude(builder);
                Logger.LogSuccess($"Feature created: {feature.Name}");

                // Refresh display
                _nx.RefreshDisplay();

                // FIX: Update state with feature and body
                _state.LastFeature = feature;
                
                // FIX: Get the body created by this extrude
                if (feature != null)
                {
                    try
                    {
                        Body[] bodies = feature.GetBodies();
                        if (bodies != null && bodies.Length > 0)
                        {
                            _state.CurrentBody = bodies[0];
                            Logger.Log($"Body created: {bodies[0].Name}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.LogWarning($"Could not get body from feature: {ex.Message}");
                    }
                }

                Logger.LogSuccess("Extrude completed!");
                return feature;
            }
            catch (Exception ex)
            {
                Logger.LogError($"ExtrudeBody failed: {ex.Message}");
                throw;
            }
        }
    }
}
