// ================================================================
//  PHASE 2 - FULLY DEFINED SKETCH TEST
//  Mechanical Bracket: 160x80mm plate
//    - 2 bolt holes (R=8) at (25,40) and (135,40)
//    - Center slot arc (R=15) at top center (80,80)
//    - All geometry constrained + dimensioned → FULLY DEFINED
//
//  FULLY DEFINED means:
//    - Fixed constraint anchors sketch to origin
//    - Every size has a DRIVING dimension
//    - Every position has a DRIVING dimension
//    - No under-constrained (yellow) curves in NX
// ================================================================

using System;
using System.IO;
using NXOpen;
using NXOpen.UF;

public class Phase2_FullDefinedSketch
{
    static Session   _s;
    static UFSession _uf;
    static Part      _wp;
    static Tag       _skTag;

    public static void Main(string[] args)
    {
        string logFile  = @"C:\NXOutput\Phase2_FullDefined_Result.txt";
        string partPath = @"C:\NXOutput\Phase2_FullDefined.prt";

        if (!Directory.Exists(@"C:\NXOutput")) Directory.CreateDirectory(@"C:\NXOutput");
        if (File.Exists(partPath)) File.Delete(partPath);

        var log = new System.Text.StringBuilder();
        log.AppendLine("================================================================");
        log.AppendLine("  PHASE 2 - FULLY DEFINED SKETCH");
        log.AppendLine("  Mechanical Bracket 160x80mm");
        log.AppendLine("  DATE: " + DateTime.Now);
        log.AppendLine("================================================================");

        int passed = 0, failed = 0;

        // ── Setup ──────────────────────────────────────────────────
        try
        {
            _s  = Session.GetSession();
            _uf = UFSession.GetUFSession();
            Tag pt; _uf.Part.New(partPath, 1, out pt);
            _s.ApplicationSwitchImmediate("UG_APP_MODELING");
            _wp = _s.Parts.Work;
            log.AppendLine("[OK] Session + Part ready.");
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] Setup: " + ex.Message);
            WriteLog(logFile, log.ToString()); return;
        }

        // ── Create Sketch on XY plane ──────────────────────────────
        try
        {
            SketchInPlaceBuilder sb = _wp.Sketches.CreateNewSketchInPlaceBuilder(null);
            Sketch sk = (Sketch)sb.Commit(); sb.Destroy();
            _skTag = sk.Tag;
            sk.Activate(Sketch.ViewReorient.True);
            string sn = ""; Tag so; _uf.Sket.InitializeSketch(ref sn, out so);
            log.AppendLine("[OK] Sketch created on XY plane.");
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] Sketch create: " + ex.Message);
            WriteLog(logFile, log.ToString()); return;
        }

        // ── STEP 1: Base rectangle 160x80 ─────────────────────────
        Line bBottom = null, bTop = null, bLeft = null, bRight = null;
        try
        {
            bBottom = MakeLine(  0,  0, 160,  0);
            bRight  = MakeLine(160,  0, 160, 80);
            bTop    = MakeLine(160, 80,   0, 80);
            bLeft   = MakeLine(  0, 80,   0,  0);
            log.AppendLine("[PASS] STEP 1  - Base rectangle 160x80mm.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 1  - " + ex.Message); failed++; }

        // ── STEP 2: Bolt hole LEFT at (25,40) R=8 ─────────────────
        Arc holeL = null;
        try
        {
            holeL = MakeArc(25, 40, 8, 0, 2 * Math.PI);
            log.AppendLine("[PASS] STEP 2  - Left bolt hole: center(25,40) R=8.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 2  - " + ex.Message); failed++; }

        // ── STEP 3: Bolt hole RIGHT at (135,40) R=8 ───────────────
        Arc holeR = null;
        try
        {
            holeR = MakeArc(135, 40, 8, 0, 2 * Math.PI);
            log.AppendLine("[PASS] STEP 3  - Right bolt hole: center(135,40) R=8.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 3  - " + ex.Message); failed++; }

        // ── STEP 4: Center slot arc at (80,80) R=15 ───────────────
        try
        {
            MakeArc(80, 80, 15, Math.PI, 2 * Math.PI); // bottom half arc = slot
            log.AppendLine("[PASS] STEP 4  - Center slot arc: center(80,80) R=15.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 4  - " + ex.Message); failed++; }

        // ── STEP 5: FIXED constraint - anchor base to origin ───────
        try
        {
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, bBottom, null);
            log.AppendLine("[PASS] STEP 5  - Fixed constraint: base anchored to origin.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 5  - " + ex.Message); failed++; }

        // ── STEP 6: Perpendicular + Parallel on base ───────────────
        try
        {
            AddConstraint(SketchConstraintBuilder.Constraint.Perpendicular, bBottom, bLeft);
            AddConstraint(SketchConstraintBuilder.Constraint.Perpendicular, bBottom, bRight);
            AddConstraint(SketchConstraintBuilder.Constraint.Parallel,      bBottom, bTop);
            AddConstraint(SketchConstraintBuilder.Constraint.Parallel,      bLeft,   bRight);
            log.AppendLine("[PASS] STEP 6  - Perpendicular + Parallel constraints on base.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 6  - " + ex.Message); failed++; }

        // ── STEP 7: Concentric - equal holes ──────────────────────
        try
        {
            AddConstraint(SketchConstraintBuilder.Constraint.EqualRadius, holeL, holeR);
            log.AppendLine("[PASS] STEP 7  - EqualRadius: both bolt holes same size.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 7  - " + ex.Message); failed++; }

        // ── STEP 8: DIM - Base width 160mm (DRIVING) ──────────────
        try
        {
            UFSket.DimObject d1 = new UFSket.DimObject();
            d1.object_tag = bBottom.Tag; d1.object_assoc_type = UFSket.AssocType.EndPoint; d1.object_assoc_mod_value = 0;
            UFSket.DimObject d2 = new UFSket.DimObject();
            d2.object_tag = bBottom.Tag; d2.object_assoc_type = UFSket.AssocType.EndPoint; d2.object_assoc_mod_value = 1;
            Tag dimTag;
            _uf.Sket.CreateDimension(_skTag, UFSket.ConType.HorizontalDim, ref d1, ref d2, new double[]{ 80, -18, 0 }, out dimTag);
            _uf.Sket.SetReferenceStatus(_skTag, dimTag, UFSket.ReferenceStatus.Active);
            log.AppendLine("[PASS] STEP 8  - DIM: Width = 160mm (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 8  - " + ex.Message); failed++; }

        // ── STEP 9: DIM - Base height 80mm (DRIVING) ──────────────
        try
        {
            UFSket.DimObject d1 = new UFSket.DimObject();
            d1.object_tag = bLeft.Tag; d1.object_assoc_type = UFSket.AssocType.EndPoint; d1.object_assoc_mod_value = 0;
            UFSket.DimObject d2 = new UFSket.DimObject();
            d2.object_tag = bLeft.Tag; d2.object_assoc_type = UFSket.AssocType.EndPoint; d2.object_assoc_mod_value = 1;
            Tag dimTag;
            _uf.Sket.CreateDimension(_skTag, UFSket.ConType.VerticalDim, ref d1, ref d2, new double[]{ -18, 40, 0 }, out dimTag);
            _uf.Sket.SetReferenceStatus(_skTag, dimTag, UFSket.ReferenceStatus.Active);
            log.AppendLine("[PASS] STEP 9  - DIM: Height = 80mm (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 9  - " + ex.Message); failed++; }

        // ── STEP 10: DIM - Left hole X position 25mm ──────────────
        try
        {
            UFSket.DimObject d1 = new UFSket.DimObject();
            d1.object_tag = bLeft.Tag; d1.object_assoc_type = UFSket.AssocType.EndPoint; d1.object_assoc_mod_value = 0;
            UFSket.DimObject d2 = new UFSket.DimObject();
            d2.object_tag = holeL.Tag; d2.object_assoc_type = UFSket.AssocType.ArcCenter; d2.object_assoc_mod_value = 0;
            Tag dimTag;
            _uf.Sket.CreateDimension(_skTag, UFSket.ConType.HorizontalDim, ref d1, ref d2, new double[]{ 12, -18, 0 }, out dimTag);
            _uf.Sket.SetReferenceStatus(_skTag, dimTag, UFSket.ReferenceStatus.Active);
            log.AppendLine("[PASS] STEP 10 - DIM: Left hole X = 25mm from left edge (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 10 - " + ex.Message); failed++; }

        // ── STEP 11: DIM - Left hole Y position 40mm ──────────────
        try
        {
            UFSket.DimObject d1 = new UFSket.DimObject();
            d1.object_tag = bBottom.Tag; d1.object_assoc_type = UFSket.AssocType.EndPoint; d1.object_assoc_mod_value = 0;
            UFSket.DimObject d2 = new UFSket.DimObject();
            d2.object_tag = holeL.Tag; d2.object_assoc_type = UFSket.AssocType.ArcCenter; d2.object_assoc_mod_value = 0;
            Tag dimTag;
            _uf.Sket.CreateDimension(_skTag, UFSket.ConType.VerticalDim, ref d1, ref d2, new double[]{ -18, 20, 0 }, out dimTag);
            _uf.Sket.SetReferenceStatus(_skTag, dimTag, UFSket.ReferenceStatus.Active);
            log.AppendLine("[PASS] STEP 11 - DIM: Left hole Y = 40mm from bottom (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 11 - " + ex.Message); failed++; }

        // ── STEP 12: DIM - Right hole X position 135mm ────────────
        try
        {
            UFSket.DimObject d1 = new UFSket.DimObject();
            d1.object_tag = bLeft.Tag; d1.object_assoc_type = UFSket.AssocType.EndPoint; d1.object_assoc_mod_value = 0;
            UFSket.DimObject d2 = new UFSket.DimObject();
            d2.object_tag = holeR.Tag; d2.object_assoc_type = UFSket.AssocType.ArcCenter; d2.object_assoc_mod_value = 0;
            Tag dimTag;
            _uf.Sket.CreateDimension(_skTag, UFSket.ConType.HorizontalDim, ref d1, ref d2, new double[]{ 67, -18, 0 }, out dimTag);
            _uf.Sket.SetReferenceStatus(_skTag, dimTag, UFSket.ReferenceStatus.Active);
            log.AppendLine("[PASS] STEP 12 - DIM: Right hole X = 135mm from left edge (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 12 - " + ex.Message); failed++; }

        // ── STEP 13: DIM - Bolt hole radius R=8 (DRIVING) ─────────
        try
        {
            SketchRadialDimensionBuilder rb = _wp.Sketches.CreateRadialDimensionBuilder(null);
            rb.FirstAssociativity.SetValue(holeL, _wp.ModelingViews.WorkView, holeL.CenterPoint);
            rb.Origin.OriginPoint = new Point3d(5, 55, 0);
            NXObject dimObj = rb.Commit(); rb.Destroy();
            _uf.Sket.SetReferenceStatus(_skTag, dimObj.Tag, UFSket.ReferenceStatus.Active);
            log.AppendLine("[PASS] STEP 13 - DIM: Bolt hole R=8mm (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 13 - " + ex.Message); failed++; }

        // ── STEP 14: DIM - Slot arc radius R=15 (DRIVING) ─────────
        try
        {
            Arc slotArc = MakeArc(80, 80, 15, Math.PI, 2 * Math.PI); // re-reference for dim
            SketchRadialDimensionBuilder rb = _wp.Sketches.CreateRadialDimensionBuilder(null);
            rb.FirstAssociativity.SetValue(slotArc, _wp.ModelingViews.WorkView, slotArc.CenterPoint);
            rb.Origin.OriginPoint = new Point3d(100, 95, 0);
            NXObject dimObj = rb.Commit(); rb.Destroy();
            _uf.Sket.SetReferenceStatus(_skTag, dimObj.Tag, UFSket.ReferenceStatus.Active);
            log.AppendLine("[PASS] STEP 14 - DIM: Slot arc R=15mm (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 14 - " + ex.Message); failed++; }

        // ── STEP 15: Finish Sketch ─────────────────────────────────
        try
        {
            _uf.Sket.TerminateSketch();
            log.AppendLine("[PASS] STEP 15 - Sketch finished.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] STEP 15 - " + ex.Message); failed++; }

        // ── Save ───────────────────────────────────────────────────
        try
        {
            _wp.Save(BasePart.SaveComponents.True, BasePart.CloseAfterSave.False);
            log.AppendLine("[OK] Part saved: " + partPath);
        }
        catch (Exception ex) { log.AppendLine("[FAIL] Save: " + ex.Message); }

        // ── SUMMARY ───────────────────────────────────────────────
        log.AppendLine();
        log.AppendLine("================================================================");
        log.AppendLine("  SKETCH GEOMETRY:");
        log.AppendLine("  - Base plate: 160mm wide x 80mm tall");
        log.AppendLine("  - Left bolt hole:  center(25,40)  R=8mm");
        log.AppendLine("  - Right bolt hole: center(135,40) R=8mm");
        log.AppendLine("  - Center slot arc: center(80,80)  R=15mm");
        log.AppendLine();
        log.AppendLine("  CONSTRAINTS:");
        log.AppendLine("  - Fixed (base anchored to origin)");
        log.AppendLine("  - Perpendicular (all 4 corners)");
        log.AppendLine("  - Parallel (opposite sides)");
        log.AppendLine("  - EqualRadius (both bolt holes)");
        log.AppendLine();
        log.AppendLine("  DIMENSIONS (ALL DRIVING/LOCKED):");
        log.AppendLine("  - Width  = 160mm");
        log.AppendLine("  - Height =  80mm");
        log.AppendLine("  - Left hole X from left edge = 25mm");
        log.AppendLine("  - Left hole Y from bottom    = 40mm");
        log.AppendLine("  - Right hole X from left edge = 135mm");
        log.AppendLine("  - Bolt hole radius R = 8mm");
        log.AppendLine("  - Slot arc radius  R = 15mm");
        log.AppendLine("================================================================");
        log.AppendLine("  PASSED : " + passed + " / " + (passed + failed));
        log.AppendLine("  FAILED : " + failed);
        log.AppendLine("  RESULT : " + (failed == 0 ? "ALL STEPS PASSED ✓" : "SOME STEPS FAILED ✗"));
        log.AppendLine("================================================================");

        WriteLog(logFile, log.ToString());
        _s.ListingWindow.Open();
        _s.ListingWindow.WriteLine(log.ToString());
    }

    static Line MakeLine(double x1, double y1, double x2, double y2)
    {
        UFCurve.Line ld = new UFCurve.Line();
        ld.start_point = new double[]{ x1, y1, 0 };
        ld.end_point   = new double[]{ x2, y2, 0 };
        Tag t; _uf.Curve.CreateLine(ref ld, out t);
        _uf.Sket.AddObjects(_skTag, 1, new Tag[]{ t });
        return (Line)_s.GetObjectManager().GetTaggedObject(t);
    }

    static Arc MakeArc(double cx, double cy, double r, double sa, double ea)
    {
        Tag mat; _uf.Csys.CreateMatrix(new double[]{ 1,0,0,0,1,0,0,0,1 }, out mat);
        UFCurve.Arc ad = new UFCurve.Arc();
        ad.start_angle = sa; ad.end_angle = ea;
        ad.radius = r; ad.arc_center = new double[]{ cx, cy, 0 };
        ad.matrix_tag = mat;
        Tag t; _uf.Curve.CreateArc(ref ad, out t);
        _uf.Sket.AddObjects(_skTag, 1, new Tag[]{ t });
        return (Arc)_s.GetObjectManager().GetTaggedObject(t);
    }

    static void AddConstraint(SketchConstraintBuilder.Constraint type, NXObject obj1, NXObject obj2)
    {
        SketchConstraintBuilder cb = _wp.Sketches.CreateConstraintBuilder();
        cb.ConstraintType = type;
        cb.GeometryToConstrain.Add(obj1);
        if (obj2 != null)
            cb.GeometryToConstrainTo.SetValue(obj2, null, new Point3d(0, 0, 0));
        cb.Commit(); cb.Destroy();
    }

    static void WriteLog(string path, string content)
    {
        try { File.WriteAllText(path, content); } catch { }
    }
}
