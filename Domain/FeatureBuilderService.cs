using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;
using NXCadAgent.Infrastructure;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain Service: Advanced Feature Builder
    /// Provides reusable feature methods: fillet, chamfer, pattern, cylinder
    /// </summary>
    public class FeatureBuilderService
    {
        private readonly NXWrapper _wrapper;
        private readonly CADStateManager _state;
        private readonly Session _session;

        public FeatureBuilderService()
        {
            _wrapper = new NXWrapper();
            _state = CADStateManager.Instance;
            _session = NXSession.Instance.GetSession();
        }

        private Part WorkPart => _session.Parts.Work;

        // ============================================================
        // FILLET
        // ============================================================

        /// <summary>
        /// Create fillet on edges
        /// </summary>
        public Feature CreateFillet(double radius, Edge[] edges = null)
        {
            try
            {
                Logger.Log($"Creating fillet with radius {radius}mm");

                if (WorkPart == null)
                    throw new Exception("No work part found");

                // Auto-select edges if not provided
                if (edges == null || edges.Length == 0)
                {
                    edges = GetAllEdges();
                    if (edges.Length == 0)
                        throw new Exception("No edges found for fillet");
                }

                Logger.Log($"Applying fillet to {edges.Length} edges");

                // Create edge blend builder
                EdgeBlendBuilder builder = WorkPart.Features.CreateEdgeBlendBuilder(null);
                builder.Tolerance = 0.01;

                // Add edges
                foreach (Edge edge in edges)
                {
                    ScCollector collector = WorkPart.ScCollectors.CreateCollector();
                    EdgeTangentRule rule = WorkPart.ScRules.CreateRuleEdgeTangent(edge, 0.5, false);
                    collector.ReplaceRules(new SelectionIntentRule[] { rule }, false);
                    builder.AddChainset(collector, radius);
                }

                Feature feature = builder.CommitFeature() as Feature;
                builder.Destroy();

                _state.LastFeature = feature;
                _wrapper.RefreshDisplay();

                Logger.LogSuccess($"Fillet created: {feature.Name}");
                return feature;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateFillet failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // CHAMFER
        // ============================================================

        /// <summary>
        /// Create chamfer on edges
        /// </summary>
        public Feature CreateChamfer(double distance, Edge[] edges = null)
        {
            try
            {
                Logger.Log($"Creating chamfer with distance {distance}mm");

                if (WorkPart == null)
                    throw new Exception("No work part found");

                // Auto-select edges if not provided
                if (edges == null || edges.Length == 0)
                {
                    edges = GetAllEdges();
                    if (edges.Length == 0)
                        throw new Exception("No edges found for chamfer");
                }

                Logger.Log($"Applying chamfer to {edges.Length} edges");

                // Create chamfer builder
                ChamferBuilder builder = WorkPart.Features.CreateChamferBuilder(null);
                builder.Option = ChamferBuilder.ChamferOption.SymmetricOffset;
                builder.Method = ChamferBuilder.OffsetMethod.EdgesAlongFaces;
                builder.Tolerance = 0.01;
                builder.FirstOffset.Value = distance;
                builder.SecondOffset.Value = distance;

                // Add edges
                ScCollector collector = WorkPart.ScCollectors.CreateCollector();
                foreach (Edge edge in edges)
                {
                    EdgeTangentRule rule = WorkPart.ScRules.CreateRuleEdgeTangent(edge, 0.5, false);
                    collector.AddRules(new SelectionIntentRule[] { rule });
                }
                builder.SmartCollector = collector;

                Feature feature = builder.CommitFeature() as Feature;
                builder.Destroy();

                _state.LastFeature = feature;
                _wrapper.RefreshDisplay();

                Logger.LogSuccess($"Chamfer created: {feature.Name}");
                return feature;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateChamfer failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // PATTERN
        // ============================================================

        /// <summary>
        /// Create rectangular pattern of last feature
        /// </summary>
        public Feature PatternFeature(int countX, int countY, double spacingX, double spacingY)
        {
            try
            {
                Logger.Log($"Creating pattern: {countX}x{countY}, spacing: {spacingX}x{spacingY}mm");

                if (WorkPart == null)
                    throw new Exception("No work part found");

                Feature sourceFeature = _state.LastFeature;
                if (sourceFeature == null)
                    throw new Exception("No feature to pattern. Create a feature first.");

                Logger.Log($"Patterning feature: {sourceFeature.Name}");

                // Create rectangular pattern builder
                InstanceBuilder builder = WorkPart.Features.CreateInstanceBuilder(null);
                builder.SetParentFeatureInternal(false);

                // Set source feature
                FeatureGroup featureGroup = WorkPart.Features.CreateFeatureGroup();
                featureGroup.AddFeature(sourceFeature);
                builder.SetFeaturesToInstance(featureGroup);

                // Set pattern type to rectangular
                builder.PatternType = InstanceBuilder.PatternTypeOption.Rectangular;

                // Set X direction
                builder.XDirection = new Direction(new Vector3d(1, 0, 0));
                builder.XCount.Value = countX;
                builder.XSpacing.Value = spacingX;

                // Set Y direction
                builder.YDirection = new Direction(new Vector3d(0, 1, 0));
                builder.YCount.Value = countY;
                builder.YSpacing.Value = spacingY;

                Feature pattern = builder.CommitFeature() as Feature;
                builder.Destroy();

                _state.LastFeature = pattern;
                _wrapper.RefreshDisplay();

                Logger.LogSuccess($"Pattern created: {pattern.Name}");
                return pattern;
            }
            catch (Exception ex)
            {
                Logger.LogError($"PatternFeature failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // CYLINDER
        // ============================================================

        /// <summary>
        /// Create cylinder (circle sketch + extrude)
        /// </summary>
        public CylinderResult CreateCylinder(double diameter, double height)
        {
            try
            {
                Logger.Log($"Creating cylinder: diameter={diameter}mm, height={height}mm");

                if (WorkPart == null)
                    throw new Exception("No work part found");

                _state.InitializeWithWorkPart(WorkPart);

                // Step 1: Get XY plane
                Plane plane = _wrapper.GetXYPlane();

                // Step 2: Create sketch
                Sketch sketch = _wrapper.CreateSketch(plane);
                _state.CurrentSketch = sketch;

                // Step 3: Activate sketch
                _wrapper.ActivateSketch(sketch);

                // Step 4: Draw circle
                double radius = diameter / 2.0;
                _wrapper.CreateCircle(sketch, radius);

                // Step 5: Finish sketch
                _wrapper.FinishSketch(sketch);

                // Step 6: Extrude
                ExtrudeBuilder builder = _wrapper.CreateExtrudeBuilder(sketch);
                _wrapper.SetExtrudeDirection(builder);
                _wrapper.SetExtrudeHeight(builder, height);
                Feature feature = _wrapper.CommitExtrude(builder);

                _state.LastFeature = feature;
                _wrapper.RefreshDisplay();

                Logger.LogSuccess($"Cylinder created: {feature.Name}");

                return new CylinderResult
                {
                    Success = true,
                    Sketch = sketch,
                    Feature = feature,
                    Diameter = diameter,
                    Height = height
                };
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateCylinder failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // HELPER METHODS
        // ============================================================

        private Edge[] GetAllEdges()
        {
            try
            {
                List<Edge> edges = new List<Edge>();
                Body body = _state.GetFirstSolidBody();

                if (body != null)
                {
                    foreach (Face face in body.GetFaces())
                    {
                        foreach (Edge edge in face.GetEdges())
                        {
                            if (!edges.Contains(edge))
                                edges.Add(edge);
                        }
                    }
                }

                return edges.ToArray();
            }
            catch (Exception ex)
            {
                Logger.LogError($"GetAllEdges failed: {ex.Message}");
                return new Edge[0];
            }
        }
    }

    public class CylinderResult
    {
        public bool Success { get; set; }
        public Sketch Sketch { get; set; }
        public Feature Feature { get; set; }
        public double Diameter { get; set; }
        public double Height { get; set; }
    }
}
