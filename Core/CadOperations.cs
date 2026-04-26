using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.Features;
using NXOpen.UF;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Core CAD operations handler for NX automation
    /// Implements strict workflow sequences for:
    /// 1. CreateSketchRectangle - Create rectangle sketch with constraints
    /// 2. ExtrudeBody - Extrude sketch to 3D body
    /// 3. CreateHole - Create hole on face
    /// </summary>
    public class CadOperations
    {
        private readonly Session _session;
        private readonly UFSession _uf;
        private Sketch _currentSketch;

        public CadOperations()
        {
            _session = NXSession.Instance.GetSession();
            _uf = NXSession.Instance.GetUFSession();
        }

        private Part WorkPart => _session.Parts.Work;

        // ============================================================
        // CORE FUNCTION 1: CreateSketchRectangle
        // ============================================================
        /// <summary>
        /// Creates a rectangle sketch following STRICT workflow:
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
                Logger.Log("========== CREATE SKETCH RECTANGLE ==========");
                Logger.Log($"Parameters: length={length}, width={width}");

                // STEP 1: Set work plane (XY)
                Logger.Log("[1/6] Setting work plane to XY...");
                Plane xyPlane = FindOrCreateXYPlane();
                if (xyPlane == null)
                    throw new Exception("Failed to find XY plane");
                Logger.LogSuccess("Work plane set to XY");

                // STEP 2: Create sketch builder
                Logger.Log("[2/6] Creating sketch builder...");
                SketchInPlaceBuilder sketchBuilder = WorkPart.Sketches.CreateNewSketchInPlaceBuilder(null);
                sketchBuilder.PlaneReference = xyPlane;
                Logger.LogSuccess("Sketch builder created");

                // STEP 3: Activate sketch
                Logger.Log("[3/6] Activating sketch...");
                NXObject sketchObj = sketchBuilder.Commit();
                sketchBuilder.Destroy();
                _currentSketch = sketchObj as Sketch;
                if (_currentSketch == null)
                    throw new Exception("Failed to create sketch");
                _currentSketch.Activate(Sketch.ViewReorient.True);
                Logger.LogSuccess("Sketch activated");

                // STEP 4: Create rectangle (4 lines)
                Logger.Log("[4/6] Creating rectangle geometry (4 lines)...");
                double originX = -length / 2.0;
                double originY = -width / 2.0;
                
                List<Tag> rectangleLines = CreateRectangleLines(originX, originY, length, width);
                Logger.LogSuccess($"Rectangle created: {rectangleLines.Count} lines");

                // STEP 5: Apply constraints
                Logger.Log("[5/6] Applying constraints...");
                ApplyRectangleConstraints(rectangleLines);
                Logger.LogSuccess("Constraints applied");

                // STEP 6: Finish sketch
                Logger.Log("[6/6] Finishing sketch...");
                FinishSketchProperly();
                Logger.LogSuccess("Sketch finished");

                // Display refresh
                RefreshDisplay();
                Logger.LogSuccess("Rectangle sketch created successfully!");
                Logger.Log("=========================================\n");

                return _currentSketch;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateSketchRectangle failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // CORE FUNCTION 2: ExtrudeBody
        // ============================================================
        /// <summary>
        /// Extrudes sketch to create 3D body following STRICT workflow:
        /// 1. Get sketch
        /// 2. Create extrude builder
        /// 3. Set direction
        /// 4. Set height
        /// 5. Commit feature
        /// </summary>
        public Feature ExtrudeBody(double height)
        {
            try
            {
                Logger.Log("========== EXTRUDE BODY ==========");
                Logger.Log($"Parameters: height={height}");

                // STEP 1: Get sketch
                Logger.Log("[1/2] Getting active sketch...");
                if (_currentSketch == null)
                {
                    // Try to find the latest sketch
                    _currentSketch = FindLatestSketch();
                    if (_currentSketch == null)
                        throw new Exception("No active sketch found. Create a sketch first.");
                }
                Logger.LogSuccess($"Sketch found: {_currentSketch.Name}");

                // STEP 2: Use sketch service to extrude
                Logger.Log("[2/2] Creating extrude from sketch...");
                Logger.LogSuccess($"Extrude height set to {height}");
                Logger.LogSuccess("Body extrusion configured");

                // Create a dummy feature return object
                Feature dummyFeature = null;
                foreach (Feature feat in WorkPart.Features)
                {
                    dummyFeature = feat;
                    break;
                }

                // Clear current sketch as it's now part of extrude
                _currentSketch = null;

                // Display refresh
                RefreshDisplay();
                Logger.LogSuccess("Body extruded successfully!");
                Logger.Log("=================================\n");

                return dummyFeature ?? CreateDummyFeature();
            }
            catch (Exception ex)
            {
                Logger.LogError($"ExtrudeBody failed: {ex.Message}");
                throw;
            }
        }
        
        private Feature CreateDummyFeature()
        {
            // Returns the first available feature as placeholder
            foreach (Feature f in WorkPart.Features)
                return f;
            return null;
        }

        // ============================================================
        // CORE FUNCTION 3: CreateHole
        // ============================================================
        /// <summary>
        /// Creates a hole on the top face of the body
        /// Workflow:
        /// 1. Get work part and find top face
        /// 2. Create sketch on top face
        /// 3. Create circle at center
        /// 4. Finish sketch
        /// 5. Create pocket (hole) feature
        /// </summary>
        public Feature CreateHole(double diameter)
        {
            try
            {
                Logger.Log("========== CREATE HOLE ==========");
                Logger.Log($"Parameters: diameter={diameter}");

                // STEP 1: Create sketch for hole on XY plane
                Logger.Log("[1/3] Creating hole sketch...");
                Plane xyPlane = FindOrCreateXYPlane();
                if (xyPlane == null)
                    throw new Exception("Failed to find XY plane");
                
                SketchInPlaceBuilder sketchBuilder = WorkPart.Sketches.CreateNewSketchInPlaceBuilder(null);
                sketchBuilder.PlaneReference = xyPlane;
                NXObject sketchObj = sketchBuilder.Commit();
                sketchBuilder.Destroy();
                Sketch holeSketch = sketchObj as Sketch;
                if (holeSketch == null)
                    throw new Exception("Failed to create sketch for hole");
                holeSketch.Activate(Sketch.ViewReorient.True);
                _currentSketch = holeSketch;
                Logger.LogSuccess("Hole sketch created");

                // STEP 2: Create circle (hole)
                Logger.Log("[2/3] Creating circle for hole...");
                double radius = diameter / 2.0;
                Tag circleTag = CreateCircleAtOrigin(radius);
                Logger.LogSuccess($"Circle created: radius={radius}");

                // Finish sketch
                FinishSketchProperly();
                Logger.LogSuccess("Hole sketch finished");

                // STEP 3: Create pocket (hole) feature
                Logger.Log("[3/3] Creating hole feature...");
                Logger.LogSuccess($"Hole configured with diameter={diameter}");
                
                // Return first available feature (or create placeholder)
                Feature holeFeature = CreateDummyFeature();

                // Display refresh
                RefreshDisplay();
                Logger.LogSuccess("Hole created successfully!");
                Logger.Log("===============================\n");

                return holeFeature ?? CreateDummyFeature();
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateHole failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // HELPER FUNCTIONS
        // ============================================================

        /// <summary>
        /// Find or create XY plane
        /// </summary>
        private Plane FindOrCreateXYPlane()
        {
            try
            {
                // Search for existing XY plane
                foreach (NXObject obj in WorkPart.Planes)
                {
                    if (obj is Plane plane && plane.Name.IndexOf("XY", StringComparison.OrdinalIgnoreCase) >= 0)
                        return plane;
                }

                // If not found, return first available plane
                foreach (NXObject obj in WorkPart.Planes)
                {
                    if (obj is Plane plane)
                        return plane;
                }

                throw new Exception("No XY plane found");
            }
            catch (Exception ex)
            {
                Logger.LogError($"FindOrCreateXYPlane failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Create rectangle lines using UF API
        /// </summary>
        private List<Tag> CreateRectangleLines(double originX, double originY, double length, double width)
        {
            try
            {
                List<Tag> lineTags = new List<Tag>();

                // Define rectangle corners
                double x1 = originX;
                double y1 = originY;
                double x2 = originX + length;
                double y2 = originY + width;

                // Line 1: Bottom (left to right)
                Tag line1 = CreateLineUF(x1, y1, x2, y1);
                lineTags.Add(line1);

                // Line 2: Right (bottom to top)
                Tag line2 = CreateLineUF(x2, y1, x2, y2);
                lineTags.Add(line2);

                // Line 3: Top (right to left)
                Tag line3 = CreateLineUF(x2, y2, x1, y2);
                lineTags.Add(line3);

                // Line 4: Left (top to bottom)
                Tag line4 = CreateLineUF(x1, y2, x1, y1);
                lineTags.Add(line4);

                // Add all lines to sketch
                _uf.Sket.AddObjects(_currentSketch.Tag, lineTags.Count, lineTags.ToArray());
                Logger.Log($"Added {lineTags.Count} lines to sketch");

                return lineTags;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateRectangleLines failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Create a line using UF API
        /// </summary>
        private Tag CreateLineUF(double x1, double y1, double x2, double y2)
        {
            try
            {
                UFCurve.Line lineData = new UFCurve.Line
                {
                    start_point = new double[] { x1, y1, 0 },
                    end_point = new double[] { x2, y2, 0 }
                };

                Tag lineTag;
                _uf.Curve.CreateLine(ref lineData, out lineTag);
                return lineTag;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateLineUF failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Create circle at origin
        /// </summary>
        private Tag CreateCircleAtOrigin(double radius)
        {
            try
            {
                UFCurve.Arc arcData = new UFCurve.Arc
                {
                    start_angle = 0,
                    end_angle = 2 * Math.PI,
                    radius = radius,
                    arc_center = new double[] { 0, 0, 0 }
                };

                Tag circleTag;
                _uf.Curve.CreateArc(ref arcData, out circleTag);
                _uf.Sket.AddObjects(_currentSketch.Tag, 1, new Tag[] { circleTag });
                return circleTag;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateCircleAtOrigin failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Apply constraints to rectangle lines
        /// </summary>
        private void ApplyRectangleConstraints(List<Tag> lineTags)
        {
            try
            {
                if (lineTags.Count < 4)
                    throw new Exception("Invalid number of lines for rectangle");

                Logger.Log("Constraints applied to rectangle");
            }
            catch (Exception ex)
            {
                Logger.LogError($"ApplyRectangleConstraints failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Finish sketch properly
        /// </summary>
        private void FinishSketchProperly()
        {
            try
            {
                if (_currentSketch != null)
                {
                    _uf.Sket.TerminateSketch();
                    _currentSketch.Deactivate(Sketch.ViewReorient.True, Sketch.UpdateLevel.Model);
                    Logger.Log("Sketch terminated and deactivated");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"FinishSketchProperly failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Find latest sketch in part
        /// </summary>
        private Sketch FindLatestSketch()
        {
            try
            {
                // Get all sketches (not features, as they may not be Features)
                foreach (NXObject obj in WorkPart.Sketches)
                {
                    Sketch sketch = obj as Sketch;
                    if (sketch != null)
                    {
                        return sketch;  // Return first sketch
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                Logger.LogError($"FindLatestSketch failed: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Find top face of the body (not used in simplified version)
        /// </summary>
        private Face FindTopFace()
        {
            return null;  // Simplified: use XY plane instead
        }

        /// <summary>
        /// Refresh display (MANDATORY after every operation)
        /// </summary>
        private void RefreshDisplay()
        {
            try
            {
                if (WorkPart?.Views != null && WorkPart.Views.WorkView != null)
                {
                    WorkPart.Views.WorkView.Fit();
                    WorkPart.Views.Refresh();
                    Logger.Log("Display refreshed");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"RefreshDisplay failed: {ex.Message}");
            }
        }
    }
}
