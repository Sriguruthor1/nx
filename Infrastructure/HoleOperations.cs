using System;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;

namespace NXCadAgent.Infrastructure
{
    /// <summary>
    /// Infrastructure: Stable Hole Operations
    /// Implements proper NX hole workflow with error handling
    /// WORKFLOW: Get body → Create builder → Set position → Set diameter → Commit
    /// </summary>
    public class HoleOperations
    {
        private readonly Session _session;
        private readonly Part _workPart;

        public HoleOperations()
        {
            _session = Session.GetSession();
            _workPart = _session.Parts.Work;

            if (_workPart == null)
            {
                throw new InvalidOperationException("No work part loaded. Please open or create a part file.");
            }

            Logger.Log("HoleOperations initialized");
        }

        // ============================================================
        // CREATE HOLE - STABLE WORKFLOW
        // ============================================================

        /// <summary>
        /// Create hole on body face
        /// WORKFLOW: Get body → Create builder → Set position → Set diameter → Commit
        /// </summary>
        public HoleResult CreateHole(double diameter, Point3d position)
        {
            HolePackageBuilder holeBuilder = null;

            try
            {
                Logger.Log("========== CREATE HOLE ==========");
                Logger.Log(string.Format("Diameter: {0} mm", diameter));
                Logger.Log(string.Format("Position: ({0}, {1}, {2})", position.X, position.Y, position.Z));

                // Validate inputs
                if (diameter <= 0)
                {
                    throw new ArgumentException("Diameter must be positive");
                }

                // STEP 1: Get target body
                Logger.Log("Step 1: Finding target body");
                Body targetBody = FindTargetBody();

                if (targetBody == null)
                {
                    throw new InvalidOperationException("No solid body found for hole placement");
                }

                Logger.Log(string.Format("Target body: {0}", targetBody.Name));

                // STEP 2: Create hole builder
                Logger.Log("Step 2: Creating hole builder");
                holeBuilder = _workPart.Features.HolePackage.CreateHolePackageBuilder(null);

                if (holeBuilder == null)
                {
                    throw new InvalidOperationException("Failed to create hole builder");
                }

                // STEP 3: Set hole type and parameters
                Logger.Log("Step 3: Configuring hole parameters");

                // Set hole type to simple
                holeBuilder.Type = HolePackageBuilder.Types.Simple;

                // Set diameter
                holeBuilder.GeneralSimpleHole.Diameter.RightHandSide = diameter.ToString();

                // Set depth (through all)
                holeBuilder.GeneralSimpleHole.Depth.RightHandSide = "100"; // Default depth
                holeBuilder.GeneralSimpleHole.DepthLimit = HoleDepthLimit.Value;

                // STEP 4: Set position
                Logger.Log("Step 4: Setting hole position");

                // Find top face for hole placement
                Face topFace = FindTopFace(targetBody);

                if (topFace == null)
                {
                    throw new InvalidOperationException("Could not find suitable face for hole placement");
                }

                // Create point for hole location
                Point holePoint = _workPart.Points.CreatePoint(position);

                // Set hole placement
                holeBuilder.HolePosition.SetPositionMethod(HolePositionData.PositionMethodType.PointOnFace);
                holeBuilder.HolePosition.PointOnFace = holePoint;
                holeBuilder.HolePosition.PlacementFace = topFace;

                // Set direction (normal to face)
                holeBuilder.Direction = _workPart.Directions.CreateDirection(
                    position,
                    new Vector3d(0, 0, -1), // Downward direction
                    SmartObject.UpdateOption.WithinModeling
                );

                Logger.Log("Hole parameters configured");

                // STEP 5: Commit hole
                Logger.Log("Step 5: Committing hole");
                Feature holeFeature = (Feature)holeBuilder.CommitFeature();

                if (holeFeature == null)
                {
                    throw new InvalidOperationException("Failed to commit hole feature");
                }

                Logger.Log(string.Format("Hole feature created: {0}", holeFeature.Name));

                Logger.LogSuccess("Hole created successfully");
                Logger.Log("=================================\n");

                return new HoleResult
                {
                    Success = true,
                    Feature = holeFeature,
                    Message = string.Format("Hole created: diameter={0}mm", diameter)
                };
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("CreateHole failed: {0}", ex.Message));

                return new HoleResult
                {
                    Success = false,
                    Feature = null,
                    Message = ex.Message
                };
            }
            finally
            {
                // Cleanup: Destroy builder
                if (holeBuilder != null)
                {
                    try
                    {
                        holeBuilder.Destroy();
                        Logger.Log("Hole builder destroyed");
                    }
                    catch (Exception ex)
                    {
                        Logger.LogWarning(string.Format("Failed to destroy builder: {0}", ex.Message));
                    }
                }
            }
        }

        // ============================================================
        // CREATE HOLE WITH AUTO-POSITION
        // ============================================================

        /// <summary>
        /// Create hole at default position (center of top face)
        /// </summary>
        public HoleResult CreateHoleAuto(double diameter)
        {
            try
            {
                Logger.Log("Creating hole with auto-positioning...");

                // Find target body
                Body targetBody = FindTargetBody();

                if (targetBody == null)
                {
                    throw new InvalidOperationException("No solid body found");
                }

                // Get body bounding box to find center
                Point3d centerPosition = GetBodyCenter(targetBody);

                Logger.Log(string.Format("Auto-position: ({0}, {1}, {2})", 
                    centerPosition.X, centerPosition.Y, centerPosition.Z));

                // Create hole at center
                return CreateHole(diameter, centerPosition);
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("CreateHoleAuto failed: {0}", ex.Message));

                return new HoleResult
                {
                    Success = false,
                    Feature = null,
                    Message = ex.Message
                };
            }
        }

        // ============================================================
        // HELPER: FIND TARGET BODY
        // ============================================================

        private Body FindTargetBody()
        {
            try
            {
                BodyCollection bodies = _workPart.Bodies;

                if (bodies.ToArray().Length == 0)
                {
                    return null;
                }

                // Find first solid body
                foreach (Body body in bodies)
                {
                    if (body.IsSolidBody)
                    {
                        return body;
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("FindTargetBody failed: {0}", ex.Message));
                return null;
            }
        }

        // ============================================================
        // HELPER: FIND TOP FACE
        // ============================================================

        private Face FindTopFace(Body body)
        {
            try
            {
                Face[] faces = body.GetFaces();

                if (faces == null || faces.Length == 0)
                {
                    return null;
                }

                // Find face with highest Z coordinate
                Face topFace = null;
                double maxZ = double.MinValue;

                foreach (Face face in faces)
                {
                    // Get face center
                    double[] uvParams = new double[2];
                    face.GetUVCentroid(out uvParams[0], out uvParams[1]);

                    Point3d faceCenter = face.Evaluate(uvParams[0], uvParams[1]);

                    if (faceCenter.Z > maxZ)
                    {
                        maxZ = faceCenter.Z;
                        topFace = face;
                    }
                }

                return topFace;
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("FindTopFace failed: {0}", ex.Message));
                return null;
            }
        }

        // ============================================================
        // HELPER: GET BODY CENTER
        // ============================================================

        private Point3d GetBodyCenter(Body body)
        {
            try
            {
                // Get body bounding box
                double[] boundingBox = new double[6];
                body.GetBoundingBox(out boundingBox);

                // Calculate center
                double centerX = (boundingBox[0] + boundingBox[3]) / 2.0;
                double centerY = (boundingBox[1] + boundingBox[4]) / 2.0;
                double centerZ = boundingBox[5]; // Top Z coordinate

                return new Point3d(centerX, centerY, centerZ);
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("GetBodyCenter failed: {0}", ex.Message));
                return new Point3d(0, 0, 0);
            }
        }
    }

    // ============================================================
    // RESULT CLASS
    // ============================================================

    public class HoleResult
    {
        public bool Success { get; set; }
        public Feature Feature { get; set; }
        public string Message { get; set; }
    }
}
