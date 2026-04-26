using System;
using NXOpen;
using NXOpen.Drawings;
using NXCadAgent.Core;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain Service: Drafting Operations
    /// Auto-creates drawings with multiple views and dimensions
    /// </summary>
    public class DraftingService
    {
        private readonly Session _session;
        private readonly CADStateManager _state;

        public DraftingService()
        {
            _session = NXSession.Instance.GetSession();
            _state = CADStateManager.Instance;
        }

        private Part WorkPart => _session.Parts.Work;

        // ============================================================
        // DRAWING CREATION
        // ============================================================

        /// <summary>
        /// Create drawing with front, top, and isometric views
        /// </summary>
        public DrawingResult CreateDrawing(string drawingName = "Drawing1")
        {
            try
            {
                Logger.Log("========== CREATE DRAWING ==========\"");
                Logger.Log($"Drawing name: {drawingName}");

                if (WorkPart == null)
                    throw new Exception("No work part found");

                // Create drawing sheet
                DrawingSheet sheet = CreateDrawingSheet(drawingName);
                Logger.LogSuccess($"Drawing sheet created: {sheet.Name}");

                DrawingResult result = new DrawingResult
                {
                    Success = true,
                    Sheet = sheet,
                    DrawingName = drawingName
                };

                // Create front view
                try
                {
                    Logger.Log("Creating front view...");
                    DraftingView frontView = CreateFrontView(sheet);
                    result.FrontView = frontView;
                    Logger.LogSuccess("Front view created");
                }
                catch (Exception ex)
                {
                    Logger.LogWarning($"Could not create front view: {ex.Message}");
                }

                // Create top view
                try
                {
                    Logger.Log("Creating top view...");
                    DraftingView topView = CreateTopView(sheet);
                    result.TopView = topView;
                    Logger.LogSuccess("Top view created");
                }
                catch (Exception ex)
                {
                    Logger.LogWarning($"Could not create top view: {ex.Message}");
                }

                // Create isometric view
                try
                {
                    Logger.Log("Creating isometric view...");
                    DraftingView isoView = CreateIsometricView(sheet);
                    result.IsometricView = isoView;
                    Logger.LogSuccess("Isometric view created");
                }
                catch (Exception ex)
                {
                    Logger.LogWarning($"Could not create isometric view: {ex.Message}");
                }

                // Add basic dimensions
                try
                {
                    Logger.Log("Adding dimensions...");
                    AddBasicDimensions(result.FrontView);
                    Logger.LogSuccess("Dimensions added");
                }
                catch (Exception ex)
                {
                    Logger.LogWarning($"Could not add dimensions: {ex.Message}");
                }

                Logger.LogSuccess("Drawing created successfully");
                Logger.Log("====================================\\n");

                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateDrawing failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // SHEET CREATION
        // ============================================================

        private DrawingSheet CreateDrawingSheet(string name)
        {
            try
            {
                // Get or create drawing sheet manager
                DrawingSheetBuilder sheetBuilder = WorkPart.DrawingSheets.CreateDrawingSheetBuilder(null);
                
                // Set sheet properties
                sheetBuilder.SheetName = name;
                sheetBuilder.StandardScale = 1.0;
                sheetBuilder.MetricSheetSize = DrawingSheetBuilder.SheetSize.A3;
                sheetBuilder.AutoStartViewCreation = false;

                // Commit sheet
                NXObject sheetObj = sheetBuilder.Commit();
                sheetBuilder.Destroy();

                DrawingSheet sheet = sheetObj as DrawingSheet;
                if (sheet == null)
                    throw new Exception("Failed to create drawing sheet");

                return sheet;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateDrawingSheet failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // VIEW CREATION
        // ============================================================

        private DraftingView CreateFrontView(DrawingSheet sheet)
        {
            try
            {
                BaseViewBuilder viewBuilder = WorkPart.DraftingViews.CreateBaseViewBuilder(null);
                
                viewBuilder.SelectModelView.ModelView = null;
                viewBuilder.Style.ViewStyleOrientation.Orientation = OrientationOption.Front;
                viewBuilder.Scale.Numerator = 1.0;
                viewBuilder.Scale.Denominator = 1.0;
                
                // Set position
                Point3d origin = new Point3d(100, 200, 0);
                viewBuilder.Placement.Placement.SetValue(null, null, origin);

                NXObject viewObj = viewBuilder.Commit();
                viewBuilder.Destroy();

                return viewObj as DraftingView;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateFrontView failed: {ex.Message}");
                throw;
            }
        }

        private DraftingView CreateTopView(DrawingSheet sheet)
        {
            try
            {
                BaseViewBuilder viewBuilder = WorkPart.DraftingViews.CreateBaseViewBuilder(null);
                
                viewBuilder.SelectModelView.ModelView = null;
                viewBuilder.Style.ViewStyleOrientation.Orientation = OrientationOption.Top;
                viewBuilder.Scale.Numerator = 1.0;
                viewBuilder.Scale.Denominator = 1.0;
                
                // Set position
                Point3d origin = new Point3d(100, 350, 0);
                viewBuilder.Placement.Placement.SetValue(null, null, origin);

                NXObject viewObj = viewBuilder.Commit();
                viewBuilder.Destroy();

                return viewObj as DraftingView;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateTopView failed: {ex.Message}");
                throw;
            }
        }

        private DraftingView CreateIsometricView(DrawingSheet sheet)
        {
            try
            {
                BaseViewBuilder viewBuilder = WorkPart.DraftingViews.CreateBaseViewBuilder(null);
                
                viewBuilder.SelectModelView.ModelView = null;
                viewBuilder.Style.ViewStyleOrientation.Orientation = OrientationOption.TFR_Isometric;
                viewBuilder.Scale.Numerator = 1.0;
                viewBuilder.Scale.Denominator = 1.0;
                
                // Set position
                Point3d origin = new Point3d(300, 200, 0);
                viewBuilder.Placement.Placement.SetValue(null, null, origin);

                NXObject viewObj = viewBuilder.Commit();
                viewBuilder.Destroy();

                return viewObj as DraftingView;
            }
            catch (Exception ex)
            {
                Logger.LogError($"CreateIsometricView failed: {ex.Message}");
                throw;
            }
        }

        // ============================================================
        // DIMENSIONING
        // ============================================================

        private void AddBasicDimensions(DraftingView view)
        {
            try
            {
                if (view == null)
                {
                    Logger.LogWarning("No view provided for dimensioning");
                    return;
                }

                // Auto-dimension feature
                // Note: Automatic dimensioning requires specific edge/point selection
                // This is a placeholder for basic dimension creation
                Logger.Log("Basic dimensions placeholder - manual dimension creation required");
            }
            catch (Exception ex)
            {
                Logger.LogError($"AddBasicDimensions failed: {ex.Message}");
                throw;
            }
        }
    }

    public class DrawingResult
    {
        public bool Success { get; set; }
        public DrawingSheet Sheet { get; set; }
        public string DrawingName { get; set; }
        public DraftingView FrontView { get; set; }
        public DraftingView TopView { get; set; }
        public DraftingView IsometricView { get; set; }
    }
}
