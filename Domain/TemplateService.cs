using System;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain Service: Part Templates
    /// Provides reusable templates for common parts
    /// </summary>
    public class TemplateService
    {
        private readonly PlateService _plateService;
        private readonly FeatureBuilderService _featureBuilder;
        private readonly CADStateManager _state;

        public TemplateService()
        {
            _plateService = new PlateService();
            _featureBuilder = new FeatureBuilderService();
            _state = CADStateManager.Instance;
        }

        // ============================================================
        // PLATE TEMPLATE
        // ============================================================

        /// <summary>
        /// Standard plate with 4 corner holes and filleted edges
        /// </summary>
        public PlateResult PlateTemplate(double length = 100, double width = 50, double height = 10)
        {
            try
            {
                Logger.Log("========== PLATE TEMPLATE ==========");
                Logger.Log(string.Format("Creating standard plate: {0}x{1}x{2}mm", length, width, height));

                PlateOptions options = new PlateOptions
                {
                    AddHoles = true,
                    HoleCount = 4,
                    HoleDiameter = 8,
                    AddFillets = true,
                    FilletRadius = 2
                };

                PlateResult result = _plateService.CreatePlate(length, width, height, options);

                Logger.LogSuccess("Plate template created");
                Logger.Log("====================================\n");

                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("PlateTemplate failed: {0}", ex.Message));
                throw;
            }
        }

        // ============================================================
        // SHAFT TEMPLATE
        // ============================================================

        /// <summary>
        /// Standard shaft (cylinder with chamfered ends)
        /// </summary>
        public ShaftResult ShaftTemplate(double diameter = 20, double length = 100)
        {
            try
            {
                Logger.Log("========== SHAFT TEMPLATE ==========");
                Logger.Log(string.Format("Creating standard shaft: diameter={0}mm, length={1}mm", diameter, length));

                // Create cylinder
                CylinderResult cylinder = _featureBuilder.CreateCylinder(diameter, length);

                // Add chamfers to ends
                Feature chamfer = null;
                try
                {
                    chamfer = _featureBuilder.CreateChamfer(1.0);
                }
                catch (Exception ex)
                {
                    Logger.LogWarning(string.Format("Could not add chamfer: {0}", ex.Message));
                }

                Logger.LogSuccess("Shaft template created");
                Logger.Log("====================================\n");

                return new ShaftResult
                {
                    Success = true,
                    Sketch = cylinder.Sketch,
                    Feature = cylinder.Feature,
                    Chamfer = chamfer,
                    Diameter = diameter,
                    Length = length
                };
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("ShaftTemplate failed: {0}", ex.Message));
                throw;
            }
        }

        // ============================================================
        // BLOCK TEMPLATE
        // ============================================================

        /// <summary>
        /// Standard block (rectangular solid with filleted edges)
        /// </summary>
        public PlateResult BlockTemplate(double length = 50, double width = 50, double height = 50)
        {
            try
            {
                Logger.Log("========== BLOCK TEMPLATE ==========");
                Logger.Log(string.Format("Creating standard block: {0}x{1}x{2}mm", length, width, height));

                PlateOptions options = new PlateOptions
                {
                    AddFillets = true,
                    FilletRadius = 3
                };

                PlateResult result = _plateService.CreatePlate(length, width, height, options);

                Logger.LogSuccess("Block template created");
                Logger.Log("====================================\n");

                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("BlockTemplate failed: {0}", ex.Message));
                throw;
            }
        }

        // ============================================================
        // BOLT TEMPLATE
        // ============================================================

        /// <summary>
        /// Simple bolt (cylinder representing bolt body)
        /// </summary>
        public CylinderResult BoltTemplate(double diameter = 10, double length = 30)
        {
            try
            {
                Logger.Log("========== BOLT TEMPLATE ==========");
                Logger.Log(string.Format("Creating bolt: diameter={0}mm, length={1}mm", diameter, length));

                CylinderResult result = _featureBuilder.CreateCylinder(diameter, length);

                Logger.LogSuccess("Bolt template created");
                Logger.Log("====================================\n");

                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("BoltTemplate failed: {0}", ex.Message));
                throw;
            }
        }
    }

    public class ShaftResult
    {
        public bool Success { get; set; }
        public Sketch Sketch { get; set; }
        public Feature Feature { get; set; }
        public Feature Chamfer { get; set; }
        public double Diameter { get; set; }
        public double Length { get; set; }
    }
}
