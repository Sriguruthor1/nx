using System;
using NXOpen;
using NXOpen.Features;
using NXOpen.GeometricUtilities;
using NXCadAgent.Core;

namespace NXCadAgent.Infrastructure
{
    /// <summary>
    /// Infrastructure: Stable Extrude Operations
    /// Implements proper NX extrude workflow with error handling
    /// WORKFLOW: Get sketch → Create builder → Set direction → Set height → Commit
    /// </summary>
    public class ExtrudeOperations
    {
        private readonly Session _session;
        private readonly Part _workPart;

        public ExtrudeOperations()
        {
            _session = Session.GetSession();
            _workPart = _session.Parts.Work;

            if (_workPart == null)
            {
                throw new InvalidOperationException("No work part loaded. Please open or create a part file.");
            }

            Logger.Log("ExtrudeOperations initialized");
        }

        // ============================================================
        // EXTRUDE BODY - STABLE WORKFLOW
        // ============================================================

        /// <summary>
        /// Extrude sketch to create solid body
        /// WORKFLOW: Get sketch → Create builder → Set direction → Set height → Commit
        /// </summary>
        public ExtrudeResult ExtrudeBody(Sketch sketch, double height)
        {
            ExtrudeBuilder extrudeBuilder = null;

            try
            {
                Logger.Log("========== EXTRUDE BODY ==========");
                Logger.Log(string.Format("Height: {0} mm", height));

                // Validate inputs
                if (sketch == null)
                {
                    throw new ArgumentNullException("sketch", "Sketch cannot be null");
                }

                if (height <= 0)
                {
                    throw new ArgumentException("Height must be positive");
                }

                // STEP 1: Get sketch
                Logger.Log(string.Format("Step 1: Using sketch: {0}", sketch.Name));

                // Verify sketch is valid and has geometry
                if (sketch.GetAllGeometry().Length == 0)
                {
                    throw new InvalidOperationException("Sketch has no geometry");
                }

                // STEP 2: Create extrude builder
                Logger.Log("Step 2: Creating extrude builder");
                extrudeBuilder = _workPart.Features.CreateExtrudeBuilder(null);

                if (extrudeBuilder == null)
                {
                    throw new InvalidOperationException("Failed to create extrude builder");
                }

                // STEP 3: Set sketch as section
                Logger.Log("Step 3: Setting sketch section");
                Section section = _workPart.Sections.CreateSection();
                section.AddToSection(
                    sketch.GetAllGeometry(),
                    null,
                    null,
                    null,
                    new Point3d(0, 0, 0),
                    Section.Mode.Create,
                    false
                );

                extrudeBuilder.Section = section;

                // STEP 4: Set direction and limits
                Logger.Log("Step 4: Setting direction and height");
                
                // Set direction (Z-axis)
                extrudeBuilder.Direction = _workPart.Directions.CreateDirection(
                    new Point3d(0, 0, 0),
                    new Vector3d(0, 0, 1),
                    SmartObject.UpdateOption.WithinModeling
                );

                // Set limits
                extrudeBuilder.Limits.StartExtend.Value.RightHandSide = "0";
                extrudeBuilder.Limits.EndExtend.Value.RightHandSide = height.ToString();

                // Set boolean operation (create new body)
                extrudeBuilder.BooleanOperation.Type = GeometricUtilities.BooleanOperation.BooleanType.Create;

                // Set draft options (no draft)
                extrudeBuilder.Draft.FrontDraftAngle.RightHandSide = "0";
                extrudeBuilder.Draft.BackDraftAngle.RightHandSide = "0";

                // Set offset options (no offset)
                extrudeBuilder.Offset.Option = GeometricUtilities.Type.NoOffset;

                Logger.Log("Extrude parameters configured");

                // STEP 5: Commit extrude
                Logger.Log("Step 5: Committing extrude");
                Feature extrudeFeature = (Feature)extrudeBuilder.CommitFeature();

                if (extrudeFeature == null)
                {
                    throw new InvalidOperationException("Failed to commit extrude feature");
                }

                Logger.Log(string.Format("Extrude feature created: {0}", extrudeFeature.Name));

                // Get created body
                Body[] bodies = extrudeFeature.GetBodies();
                Body body = bodies != null && bodies.Length > 0 ? bodies[0] : null;

                if (body != null)
                {
                    Logger.Log(string.Format("Body created: {0}", body.Name));
                }

                Logger.LogSuccess("Extrude completed successfully");
                Logger.Log("==================================\n");

                return new ExtrudeResult
                {
                    Success = true,
                    Feature = extrudeFeature,
                    Body = body,
                    Message = string.Format("Extruded {0}mm", height)
                };
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("ExtrudeBody failed: {0}", ex.Message));

                return new ExtrudeResult
                {
                    Success = false,
                    Feature = null,
                    Body = null,
                    Message = ex.Message
                };
            }
            finally
            {
                // Cleanup: Destroy builder
                if (extrudeBuilder != null)
                {
                    try
                    {
                        extrudeBuilder.Destroy();
                        Logger.Log("Extrude builder destroyed");
                    }
                    catch (Exception ex)
                    {
                        Logger.LogWarning(string.Format("Failed to destroy builder: {0}", ex.Message));
                    }
                }
            }
        }

        // ============================================================
        // EXTRUDE WITH AUTO-SKETCH DETECTION
        // ============================================================

        /// <summary>
        /// Extrude using the most recent sketch
        /// </summary>
        public ExtrudeResult ExtrudeLastSketch(double height)
        {
            try
            {
                Logger.Log("Finding last sketch...");

                // Find most recent sketch
                Sketch lastSketch = FindLastSketch();

                if (lastSketch == null)
                {
                    throw new InvalidOperationException("No sketch found to extrude");
                }

                Logger.Log(string.Format("Found sketch: {0}", lastSketch.Name));

                // Extrude the sketch
                return ExtrudeBody(lastSketch, height);
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("ExtrudeLastSketch failed: {0}", ex.Message));

                return new ExtrudeResult
                {
                    Success = false,
                    Feature = null,
                    Body = null,
                    Message = ex.Message
                };
            }
        }

        // ============================================================
        // HELPER: FIND LAST SKETCH
        // ============================================================

        private Sketch FindLastSketch()
        {
            try
            {
                SketchCollection sketches = _workPart.Sketches;

                if (sketches.ToArray().Length == 0)
                {
                    return null;
                }

                // Return the last sketch in the collection
                Sketch[] sketchArray = sketches.ToArray();
                return sketchArray[sketchArray.Length - 1];
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("FindLastSketch failed: {0}", ex.Message));
                return null;
            }
        }
    }

    // ============================================================
    // RESULT CLASS
    // ============================================================

    public class ExtrudeResult
    {
        public bool Success { get; set; }
        public Feature Feature { get; set; }
        public Body Body { get; set; }
        public string Message { get; set; }
    }
}
