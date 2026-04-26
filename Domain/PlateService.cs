using System;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain Service: CreatePlate
    /// Combines CreateSketchRectangle + ExtrudeBody
    /// EXTENDED: Now supports optional holes, fillets, patterns
    /// </summary>
    public class PlateService
    {
        private readonly SketchService _sketchService;
        private readonly ExtrudeService _extrudeService;
        private readonly HoleService _holeService;
        private readonly FeatureBuilderService _featureBuilder;
        private readonly CADStateManager _state;

        public PlateService()
        {
            _sketchService = new SketchService();
            _extrudeService = new ExtrudeService();
            _holeService = new HoleService();
            _featureBuilder = new FeatureBuilderService();
            _state = CADStateManager.Instance;
        }

        /// <summary>
        /// CreatePlate: Complete workflow
        /// 1. Create rectangle sketch
        /// 2. Extrude to height
        /// </summary>
        public PlateResult CreatePlate(double length, double width, double height)
        {
            return CreatePlate(length, width, height, new PlateOptions());
        }

        /// <summary>
        /// CreatePlate: Extended workflow with optional features
        /// 1. Create rectangle sketch
        /// 2. Extrude to height
        /// 3. Optional: Add holes
        /// 4. Optional: Add fillets
        /// 5. Optional: Create pattern
        /// </summary>
        public PlateResult CreatePlate(double length, double width, double height, PlateOptions options)
        {
            try
            {
                Logger.Log("========== CREATE PLATE (EXTENDED) ==========");
                Logger.Log($"Parameters: {length} x {width} x {height}");
                Logger.Log($"Options: Holes={options.AddHoles}, Fillets={options.AddFillets}, Pattern={options.CreatePattern}");

                // Initialize state
                Session session = NXSession.Instance.GetSession();
                Part workPart = session.Parts.Work;
                if (workPart == null)
                    throw new Exception("No work part found. Please open or create a part in NX.");
                
                _state.InitializeWithWorkPart(workPart);

                // Validation
                if (length <= 0 || width <= 0 || height <= 0)
                    throw new ArgumentException("All dimensions must be positive");

                // Step 1: Create rectangle sketch
                Logger.Log("[1/N] Creating rectangle sketch...");
                Sketch sketch = _sketchService.CreateSketchRectangle(length, width);
                Logger.LogSuccess($"Sketch created: {sketch.Name}");

                // Step 2: Extrude body
                Logger.Log("[2/N] Extruding body...");
                Feature feature = _extrudeService.ExtrudeBody(sketch, height);
                Logger.LogSuccess($"Body extruded: {feature.Name}");

                PlateResult result = new PlateResult
                {
                    Success = true,
                    Sketch = sketch,
                    Feature = feature,
                    Length = length,
                    Width = width,
                    Height = height
                };

                // Step 3: Optional holes
                if (options.AddHoles)
                {
                    Logger.Log("[3/N] Adding holes...");
                    for (int i = 0; i < options.HoleCount; i++)
                    {
                        Feature hole = _holeService.CreateHole(options.HoleDiameter);
                        result.Holes.Add(hole);
                    }
                    Logger.LogSuccess($"{options.HoleCount} holes added");
                }

                // Step 4: Optional fillets
                if (options.AddFillets)
                {
                    Logger.Log("[4/N] Adding fillets...");
                    Feature fillet = _featureBuilder.CreateFillet(options.FilletRadius);
                    result.Fillet = fillet;
                    Logger.LogSuccess("Fillets added");
                }

                // Step 5: Optional pattern
                if (options.CreatePattern && _state.LastFeature != null)
                {
                    Logger.Log("[5/N] Creating pattern...");
                    Feature pattern = _featureBuilder.PatternFeature(
                        options.PatternCountX, 
                        options.PatternCountY,
                        options.PatternSpacingX,
                        options.PatternSpacingY);
                    result.Pattern = pattern;
                    Logger.LogSuccess("Pattern created");
                }

                Logger.LogSuccess("Plate created successfully!");
                Logger.Log("============================================\n");

                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreatePlate failed: {ex.Message}");
                throw;
            }
        }
    }

    public class PlateResult
    {
        public bool Success { get; set; }
        public Sketch Sketch { get; set; }
        public Feature Feature { get; set; }
        public double Length { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public System.Collections.Generic.List<Feature> Holes { get; set; } = new System.Collections.Generic.List<Feature>();
        public Feature Fillet { get; set; }
        public Feature Pattern { get; set; }
    }

    public class PlateOptions
    {
        public bool AddHoles { get; set; } = false;
        public int HoleCount { get; set; } = 4;
        public double HoleDiameter { get; set; } = 10;
        
        public bool AddFillets { get; set; } = false;
        public double FilletRadius { get; set; } = 2;
        
        public bool CreatePattern { get; set; } = false;
        public int PatternCountX { get; set; } = 2;
        public int PatternCountY { get; set; } = 2;
        public double PatternSpacingX { get; set; } = 50;
        public double PatternSpacingY { get; set; } = 50;
    }
}
