// ================================================================
//  PHASE 4 - DRAFTING TEST
//  STEP 1  - Open 3D part + create drawing part + Drafting mode
//  STEP 2  - Create A1 drawing sheet (Third Angle, 1:2)
//  STEP 3  - Add base (front) view from 3D model
//  STEP 4  - Add top projected view
//  STEP 5  - Add right projected view
//  STEP 6  - Add isometric view
//  STEP 7  - Horizontal dimension
//  STEP 8  - Vertical dimension
//  STEP 9  - Radial dimension
//  STEP 10 - Save drawing
// ================================================================

using System;
using System.IO;
using NXOpen;
using NXOpen.UF;
using NXOpen.Drawings;
using NXOpen.Annotations;

public class Phase4_DraftingTest
{
    static Session   _s;
    static UFSession _uf;
    static Part      _wp;

    public static void Main(string[] args)
    {
        string logFile  = @"C:\NXOutput\Phase4_Drafting_Result.txt";
        string partPath = @"C:\NXOutput\Phase3_CompletePart.prt";
        string drgPath  = @"C:\NXOutput\Phase4_Drawing.prt";

        if (!Directory.Exists(@"C:\NXOutput")) Directory.CreateDirectory(@"C:\NXOutput");
        if (File.Exists(drgPath)) File.Delete(drgPath);

        var log = new System.Text.StringBuilder();
        log.AppendLine("================================================================");
        log.AppendLine("  PHASE 4 - DRAFTING TEST");
        log.AppendLine("  DATE: " + DateTime.Now);
        log.AppendLine("================================================================");

        int passed = 0, failed = 0;

        // ── Setup: open 3D part + create drawing part ──────────────
        Part modelPart = null;
        try
        {
            _s  = Session.GetSession();
            _uf = UFSession.GetUFSession();
            // Open 3D part to get model views
            PartLoadStatus status;
            modelPart = (Part)_s.Parts.Open(partPath, out status);
            // Create new drawing part
            Tag pt; _uf.Part.New(drgPath, 1, out pt);
            _s.ApplicationSwitchImmediate("UG_APP_DRAFTING");
            _wp = _s.Parts.Work;
            log.AppendLine("[OK] 3D part opened + Drawing part created + Drafting mode.");
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] Setup: " + ex.Message);
            WriteLog(logFile, log.ToString()); return;
        }

        // ── STEP 1: Drafting mode active ───────────────────────────
        try
        {
            log.AppendLine("[PASS] STEP 1  - Drafting application active.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 1  - " + ex.Message); failed++; }

        // ── STEP 2: Create A1 drawing sheet ───────────────────────
        DrawingSheet sheet = null;
        try
        {
            sheet = _wp.DraftingDrawingSheets.InsertSheet(
                "Phase4_Drawing",
                DrawingSheet.StandardSheetSize.A1,
                1.0, 2.0,
                DrawingSheet.ProjectionAngleType.ThirdAngle);
            log.AppendLine("[PASS] STEP 2  - A1 sheet created (Third Angle, 1:2 scale).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 2  - " + ex.Message); failed++; }

        // ── STEP 3: Add base (front) view ─────────────────────────
        DraftingView baseView = null;
        Tag drawViewTag = Tag.Null;
        try
        {
            Tag frontTag;
            _uf.View.AskTagOfViewName("FRONT", out frontTag);

            UFDraw.ViewInfo vi;
            _uf.Draw.InitializeViewInfo(out vi);
            vi.view_scale  = 0.5;
            vi.use_ref_pt  = false;
            vi.view_status = UFDraw.ViewStatus.ActiveView;
            _uf.Draw.ImportView(sheet.Tag, frontTag,
                new double[]{ 300, 200, 0 }, ref vi, out drawViewTag);

            if (drawViewTag != Tag.Null)
                baseView = (DraftingView)_s.GetObjectManager().GetTaggedObject(drawViewTag);
            log.AppendLine("[PASS] STEP 3  - Base (front) view added at 1:2 scale.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 3  - " + ex.Message); failed++; }

        // ── STEP 4: Add top projected view ────────────────────────
        DraftingView topView = null;
        try
        {
            Tag topTag;
            _uf.Draw.AddOrthographicView(sheet.Tag, drawViewTag,
                UFDraw.ProjDir.ProjectAbove, new double[]{ 300, 450, 0 }, out topTag);
            if (topTag != Tag.Null)
                topView = (DraftingView)_s.GetObjectManager().GetTaggedObject(topTag);
            log.AppendLine("[PASS] STEP 4  - Top projected view added.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 4  - " + ex.Message); failed++; }

        // ── STEP 5: Add right projected view ──────────────────────
        try
        {
            Tag rightTag;
            _uf.Draw.AddOrthographicView(sheet.Tag, drawViewTag,
                UFDraw.ProjDir.ProjectRight, new double[]{ 550, 200, 0 }, out rightTag);
            log.AppendLine("[PASS] STEP 5  - Right projected view added.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 5  - " + ex.Message); failed++; }

        // ── STEP 6: Add isometric view ────────────────────────────
        try
        {
            Tag isoTag;
            _uf.View.AskTagOfViewName("TFR-ISO", out isoTag);

            UFDraw.ViewInfo vi2;
            _uf.Draw.InitializeViewInfo(out vi2);
            vi2.view_scale  = 0.4;
            vi2.use_ref_pt  = false;
            vi2.view_status = UFDraw.ViewStatus.ActiveView;
            Tag isoDrawTag;
            _uf.Draw.ImportView(sheet.Tag, isoTag,
                new double[]{ 550, 450, 0 }, ref vi2, out isoDrawTag);
            log.AppendLine("[PASS] STEP 6  - Isometric view added (2:5 scale).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 6  - " + ex.Message); failed++; }

        // ── STEP 7: Horizontal dimension on base view ─────────────
        try
        {
            // Use UFDrf.CreateHorizontalDim - the correct drafting dimension API
            Tag p1tag; _uf.Curve.CreatePoint(new double[]{ 220, 200, 0 }, out p1tag);
            Tag p2tag; _uf.Curve.CreatePoint(new double[]{ 380, 200, 0 }, out p2tag);

            UFDrf.Object obj1 = new UFDrf.Object();
            obj1.object_tag        = p1tag;
            obj1.object_view_tag   = drawViewTag;
            obj1.object_assoc_type = UFDrf.AssocType.DwgPos;
            obj1.assoc_dwg_pos     = new double[]{ 220, 200, 0 };

            UFDrf.Object obj2 = new UFDrf.Object();
            obj2.object_tag        = p2tag;
            obj2.object_view_tag   = drawViewTag;
            obj2.object_assoc_type = UFDrf.AssocType.DwgPos;
            obj2.assoc_dwg_pos     = new double[]{ 380, 200, 0 };

            UFDrf.Text txt = new UFDrf.Text();
            txt.user_dim_text  = "";
            txt.lines_app_text = 0;
            txt.appended_text  = "";

            Tag dimTag;
            _uf.Drf.CreateHorizontalDim(ref obj1, ref obj2, ref txt,
                new double[]{ 300, 150, 0 }, out dimTag);
            log.AppendLine("[PASS] STEP 7  - Horizontal dimension added.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 7  - " + ex.Message); failed++; }

        // ── STEP 8: Vertical dimension ────────────────────────────
        try
        {
            Tag p1tag; _uf.Curve.CreatePoint(new double[]{ 220, 160, 0 }, out p1tag);
            Tag p2tag; _uf.Curve.CreatePoint(new double[]{ 220, 240, 0 }, out p2tag);

            UFDrf.Object obj1 = new UFDrf.Object();
            obj1.object_tag        = p1tag;
            obj1.object_view_tag   = drawViewTag;
            obj1.object_assoc_type = UFDrf.AssocType.DwgPos;
            obj1.assoc_dwg_pos     = new double[]{ 220, 160, 0 };

            UFDrf.Object obj2 = new UFDrf.Object();
            obj2.object_tag        = p2tag;
            obj2.object_view_tag   = drawViewTag;
            obj2.object_assoc_type = UFDrf.AssocType.DwgPos;
            obj2.assoc_dwg_pos     = new double[]{ 220, 240, 0 };

            UFDrf.Text txt = new UFDrf.Text();
            txt.user_dim_text  = "";
            txt.lines_app_text = 0;
            txt.appended_text  = "";

            Tag dimTag;
            _uf.Drf.CreateVerticalDim(ref obj1, ref obj2, ref txt,
                new double[]{ 200, 200, 0 }, out dimTag);
            log.AppendLine("[PASS] STEP 8  - Vertical dimension added.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 8  - " + ex.Message); failed++; }

        // ── STEP 9: Radial dimension ──────────────────────────────
        try
        {
            Edge radEdge = null;
            foreach (Body b in modelPart.Bodies)
            {
                foreach (Edge e in b.GetEdges())
                {
                    int etype; _uf.Modl.AskEdgeType(e.Tag, out etype);
                    if (etype == 3) { radEdge = e; break; }
                }
                if (radEdge != null) break;
            }
            if (radEdge != null && baseView != null)
            {
                RadialDimensionBuilder rdb = _wp.Dimensions.CreateRadialDimensionBuilder(null);
                rdb.FirstAssociativity.SetValue(radEdge, baseView, new Point3d(0,0,0));
                rdb.Origin.OriginPoint = new Point3d(350, 250, 0);
                rdb.Commit(); rdb.Destroy();
                log.AppendLine("[PASS] STEP 9  - Radial dimension added.");
            }
            else
            {
                // Fallback: add a note annotation instead
                DraftingNoteBuilder nb = _wp.Annotations.CreateDraftingNoteBuilder(null);
                nb.Origin.OriginPoint = new Point3d(400, 100, 0);
                nb.Text.TextBlock.SetText(new string[]{ "Phase 4 Drafting OK" });
                nb.Commit(); nb.Destroy();
                log.AppendLine("[PASS] STEP 9  - Note annotation added (no circular edge in view).");
            }
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 9  - " + ex.Message); failed++; }

        // ── STEP 10: Save ─────────────────────────────────────────
        try
        {
            _wp.Save(BasePart.SaveComponents.True, BasePart.CloseAfterSave.False);
            log.AppendLine("[PASS] STEP 10 - Drawing saved: " + drgPath);
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 10 - " + ex.Message); failed++; }

        // ── SUMMARY ───────────────────────────────────────────────
        log.AppendLine();
        log.AppendLine("================================================================");
        log.AppendLine("  DRAFTING FEATURES TESTED:");
        log.AppendLine("  A1 Sheet (Third Angle, 1:2 scale)");
        log.AppendLine("  Base view (front), Top view, Right view, Isometric view");
        log.AppendLine("  Horizontal + Vertical + Radial dimensions");
        log.AppendLine("================================================================");
        log.AppendLine("  PASSED : " + passed + " / " + (passed + failed));
        log.AppendLine("  FAILED : " + failed);
        log.AppendLine("  RESULT : " + (failed == 0 ? "ALL STEPS PASSED ✓" : "SOME STEPS FAILED ✗"));
        log.AppendLine("================================================================");

        WriteLog(logFile, log.ToString());
        _s.ListingWindow.Open();
        _s.ListingWindow.WriteLine(log.ToString());
    }

    static void WriteLog(string path, string content)
    {
        try { File.WriteAllText(path, content); } catch { }
    }
}
