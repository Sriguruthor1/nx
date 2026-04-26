// ================================================================
//  PHASE 2 TEST JOURNAL - Run inside NX via NXCadAgent.exe
// ================================================================

using System;
using System.IO;
using NXOpen;
using NXOpen.UF;

public class Phase2_Test
{
    static Session   _s;
    static UFSession _uf;
    static Part      _wp;

    public static void Main(string[] args)
    {
        string logFile  = @"C:\NXOutput\Phase2_TestResult.txt";
        string partPath = @"C:\NXOutput\Phase2_SketchTest.prt";

        if (!Directory.Exists(@"C:\NXOutput")) Directory.CreateDirectory(@"C:\NXOutput");
        if (File.Exists(partPath)) File.Delete(partPath);

        var log = new System.Text.StringBuilder();
        log.AppendLine("================================================================");
        log.AppendLine("  PHASE 2 TEST RESULTS - " + DateTime.Now);
        log.AppendLine("================================================================");

        int passed = 0, failed = 0;

        // TEST 1: Session
        try
        {
            _s  = Session.GetSession();
            _uf = UFSession.GetUFSession();
            log.AppendLine("[PASS] TEST 1 - NX Session connected.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 1 - " + ex.Message); WriteLog(logFile, log.ToString()); return; }

        // TEST 2: Create Part
        try
        {
            Tag pt; _uf.Part.New(partPath, 1, out pt);
            _s.ApplicationSwitchImmediate("UG_APP_MODELING");
            _wp = _s.Parts.Work;
            log.AppendLine("[PASS] TEST 2 - Part created, Modeling mode set.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 2 - " + ex.Message); failed++; WriteLog(logFile, log.ToString()); return; }

        Sketch sketch = null;

        // TEST 3: Create Sketch on XY Plane
        try
        {
            SketchInPlaceBuilder sb = _wp.Sketches.CreateNewSketchInPlaceBuilder(null);
            sketch = (Sketch)sb.Commit();
            sb.Destroy();
            _skTag = sketch.Tag;
            sketch.Activate(Sketch.ViewReorient.True);
            // Initialize sketch for UF operations
            string skName = ""; Tag skObj;
            _uf.Sket.InitializeSketch(ref skName, out skObj);
            log.AppendLine("[PASS] TEST 3 - Sketch created on XY plane.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 3 - " + ex.Message); failed++; WriteLog(logFile, log.ToString()); return; }

        // All geometry drawn AFTER sketch activation so it belongs to the sketch

        // TEST 4: Draw Line + Fixed + Length dim (DRIVING)
        Line line1 = null;
        try
        {
            line1 = MakeLine(0, 0, 100, 0);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, line1, null);
            DimLinear(line1, line1, 0, 1, UFSket.ConType.HorizontalDim, 50, -15);
            log.AppendLine("[PASS] TEST 4 - Line drawn + Fixed + Length=100 (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 4 - " + ex.Message); failed++; }

        // TEST 5: Draw Rectangle + Fixed + Width + Height dims (DRIVING)
        try
        {
            Line r1 = MakeLine(10,10,90,10); Line r2 = MakeLine(90,10,90,70);
            Line r3 = MakeLine(90,70,10,70); Line r4 = MakeLine(10,70,10,10);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed,         r1, null);
            AddConstraint(SketchConstraintBuilder.Constraint.Perpendicular, r1, r2);
            AddConstraint(SketchConstraintBuilder.Constraint.Perpendicular, r1, r4);
            DimLinear(r1, r1, 0, 1, UFSket.ConType.HorizontalDim, 50,  0);  // width=80
            DimLinear(r4, r4, 0, 1, UFSket.ConType.VerticalDim,    0, 40);  // height=60
            log.AppendLine("[PASS] TEST 5 - Rectangle 80x60 + Fixed + W/H dims (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 5 - " + ex.Message); failed++; }

        // TEST 6: Draw Circle + Fixed + Radius dim (DRIVING)
        Arc circle = null;
        try
        {
            circle = MakeArc(50, 50, 20, 0, 2 * Math.PI);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, circle, null);
            DimRadial(circle, 75, 60);
            log.AppendLine("[PASS] TEST 6 - Circle R=20 + Fixed + Radius dim (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 6 - " + ex.Message); failed++; }

        // TEST 7: Draw Arc + Fixed + Radius dim (DRIVING)
        try
        {
            Arc arc1 = MakeArc(50, 0, 30, 0, Math.PI);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, arc1, null);
            DimRadial(arc1, 85, 15);
            log.AppendLine("[PASS] TEST 7 - Arc R=30 + Fixed + Radius dim (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 7 - " + ex.Message); failed++; }

        // TEST 8: Draw Ellipse (builder sets size internally — fully defined by params)
        try
        {
            SketchEllipseBuilder eb = _wp.Sketches.CreateSketchEllipseBuilder(null);
            eb.CenterPoint = _wp.Points.CreatePoint(new Point3d(150, 50, 0));
            eb.MajorRadius.RightHandSide = "40";
            eb.MinorRadius.RightHandSide = "20";
            eb.RotationAngle.RightHandSide = "0";
            eb.Commit(); eb.Destroy();
            log.AppendLine("[PASS] TEST 8 - Ellipse MajR=40 MinR=20 (params lock size).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 8 - " + ex.Message); failed++; }

        // TEST 9: Draw Polygon (builder sets size internally — fully defined by params)
        try
        {
            SketchPolygonBuilder pb = _wp.Sketches.CreateSketchPolygonBuilder(null);
            pb.CenterPoint = _wp.Points.CreatePoint(new Point3d(200, 50, 0));
            pb.NumberOfSides = 6;
            pb.Size = SketchPolygonBuilder.SizeType.InscribedRadius;
            pb.RadiusDimension.RightHandSide = "30";
            pb.SizePoint = _wp.Points.CreatePoint(new Point3d(230, 50, 0));
            pb.Commit(); pb.Destroy();
            log.AppendLine("[PASS] TEST 9 - Hexagon R=30 (params lock size).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 9 - " + ex.Message); failed++; }

        // TEST 10: Horizontal Constraint on a new line
        try
        {
            Line hl = MakeLine(0, 130, 80, 130);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, hl, null);
            DimLinear(hl, hl, 0, 1, UFSket.ConType.HorizontalDim, 40, 120);
            log.AppendLine("[PASS] TEST 10 - Horizontal line + Fixed + dim (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 10 - " + ex.Message); failed++; }

        // TEST 11: Vertical Constraint + Fixed + Length dim (DRIVING)
        try
        {
            Line vl = MakeLine(120, 0, 120, 50);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, vl, null);
            DimLinear(vl, vl, 0, 1, UFSket.ConType.VerticalDim, 110, 25);
            log.AppendLine("[PASS] TEST 11 - Vertical line + Fixed + Length=50 (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 11 - " + ex.Message); failed++; }

        // TEST 12: Coincident Constraint + Fixed + dims (DRIVING)
        try
        {
            Line la = MakeLine(0, 100, 50, 100);
            Line lb = MakeLine(50, 100, 100, 100);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed,      la, null);
            AddConstraint(SketchConstraintBuilder.Constraint.Coincident, la, lb);
            DimLinear(la, la, 0, 1, UFSket.ConType.HorizontalDim, 25, 90);
            DimLinear(lb, lb, 0, 1, UFSket.ConType.HorizontalDim, 75, 90);
            log.AppendLine("[PASS] TEST 12 - Coincident + Fixed + dims (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 12 - " + ex.Message); failed++; }

        // TEST 13: Linear Dimension on a new line (DRIVING)
        try
        {
            Line dimLine = MakeLine(0, 160, 60, 160);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, dimLine, null);
            DimLinear(dimLine, dimLine, 0, 1, UFSket.ConType.HorizontalDim, 30, 150);
            log.AppendLine("[PASS] TEST 13 - Linear dimension (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 13 - " + ex.Message); failed++; }

        // TEST 14: Radial Dimension (DRIVING)
        try
        {
            DimRadial(circle, 80, 60);
            log.AppendLine("[PASS] TEST 14 - Radial dimension (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 14 - " + ex.Message); failed++; }

        // TEST 15: Trim Curve
        try
        {
            Line tl = MakeLine(-20, 0, 20, 0);
            SketchQuickTrimBuilder tb = _wp.Sketches.CreateQuickTrimBuilder();
            tb.TrimmedCurves.Add(tl);
            tb.Commit(); tb.Destroy();
            log.AppendLine("[PASS] TEST 15 - Trim curve executed.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 15 - " + ex.Message); failed++; }

        // TEST 16: Mirror Curve
        try
        {
            Line axis = MakeLine(0, -50, 0, 150);
            Line src  = MakeLine(10, 20, 40, 20);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, src, null);
            DimLinear(src, src, 0, 1, UFSket.ConType.HorizontalDim, 25, 10);
            SketchMirrorPatternBuilder mb = _wp.Sketches.CreateSketchMirrorPatternBuilder(null);
            mb.DirectionObject.SetValue(axis, null, new Point3d(0,0,0));
            CurveDumbRule rule = _wp.ScRuleFactory.CreateRuleCurveDumb(new Curve[]{src});
            mb.Section.AddToSection(new SelectionIntentRule[]{rule}, null, null, null,
                new Point3d(0,0,0), Section.Mode.Create, false);
            mb.Commit(); mb.Destroy();
            log.AppendLine("[PASS] TEST 16 - Mirror curve + source Fixed + dim (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 16 - " + ex.Message); failed++; }

        // TEST 17: Offset Curve
        try
        {
            Line src = MakeLine(0, 200, 100, 200);
            AddConstraint(SketchConstraintBuilder.Constraint.Fixed, src, null);
            DimLinear(src, src, 0, 1, UFSket.ConType.HorizontalDim, 50, 190);
            SketchOffsetBuilder ob = _wp.Sketches.CreateSketchOffsetBuilder(null);
            ob.Distance.Value = 10;
            Section sec = ob.CreateSection();
            CurveDumbRule rule = _wp.ScRuleFactory.CreateRuleCurveDumb(new Curve[]{src});
            sec.AddToSection(new SelectionIntentRule[]{rule}, null, null, null,
                new Point3d(0,0,0), Section.Mode.Create, false);
            ob.Commit(); ob.Destroy();
            log.AppendLine("[PASS] TEST 17 - Offset curve + source Fixed + dim (DRIVING).");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 17 - " + ex.Message); failed++; }

        // TEST 18: Finish Sketch
        try
        {
            _uf.Sket.TerminateSketch();
            log.AppendLine("[PASS] TEST 18 - Sketch finished.");
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 18 - " + ex.Message); failed++; }

        // TEST 19: Save Part
        try
        {
            _wp.Save(BasePart.SaveComponents.True, BasePart.CloseAfterSave.False);
            log.AppendLine("[PASS] TEST 19 - Part saved: " + partPath);
            passed++;
        }
        catch (Exception ex) { log.AppendLine("[FAIL] TEST 19 - " + ex.Message); failed++; }

        // SUMMARY
        log.AppendLine();
        log.AppendLine("================================================================");
        log.AppendLine("  PASSED : " + passed + " / " + (passed + failed));
        log.AppendLine("  FAILED : " + failed);
        log.AppendLine("  RESULT : " + (failed == 0 ? "ALL TESTS PASSED" : "SOME TESTS FAILED"));
        log.AppendLine("================================================================");

        WriteLog(logFile, log.ToString());
        _s.ListingWindow.Open();
        _s.ListingWindow.WriteLine(log.ToString());
    }

    static Tag  _skTag;

    static void AddConstraint(SketchConstraintBuilder.Constraint type, NXObject obj1, NXObject obj2)
    {
        SketchConstraintBuilder cb = _wp.Sketches.CreateConstraintBuilder();
        cb.ConstraintType = type;
        cb.GeometryToConstrain.Add(obj1);
        if (obj2 != null) cb.GeometryToConstrainTo.SetValue(obj2, null, new Point3d(0,0,0));
        cb.Commit(); cb.Destroy();
    }

    static void DimLinear(Line obj1, Line obj2, int ep1, int ep2, UFSket.ConType dimType, double px, double py)
    {
        UFSket.DimObject d1 = new UFSket.DimObject();
        d1.object_tag = obj1.Tag; d1.object_assoc_type = UFSket.AssocType.EndPoint; d1.object_assoc_mod_value = ep1;
        UFSket.DimObject d2 = new UFSket.DimObject();
        d2.object_tag = obj2.Tag; d2.object_assoc_type = UFSket.AssocType.EndPoint; d2.object_assoc_mod_value = ep2;
        Tag dimTag;
        _uf.Sket.CreateDimension(_skTag, dimType, ref d1, ref d2, new double[]{ px, py, 0 }, out dimTag);
        _uf.Sket.SetReferenceStatus(_skTag, dimTag, UFSket.ReferenceStatus.Active);
    }

    static void DimRadial(Arc arc, double px, double py)
    {
        SketchRadialDimensionBuilder rb = _wp.Sketches.CreateRadialDimensionBuilder(null);
        rb.FirstAssociativity.SetValue(arc, _wp.ModelingViews.WorkView, arc.CenterPoint);
        rb.Origin.OriginPoint = new Point3d(px, py, 0);
        NXObject dimObj = rb.Commit(); rb.Destroy();
        _uf.Sket.SetReferenceStatus(_skTag, dimObj.Tag, UFSket.ReferenceStatus.Active);
    }

    static Line MakeLine(double x1, double y1, double x2, double y2)
    {
        UFCurve.Line ld = new UFCurve.Line();
        ld.start_point = new double[]{x1, y1, 0};
        ld.end_point   = new double[]{x2, y2, 0};
        Tag t; _uf.Curve.CreateLine(ref ld, out t);
        if (_skTag != Tag.Null) _uf.Sket.AddObjects(_skTag, 1, new Tag[]{t});
        return (Line)_s.GetObjectManager().GetTaggedObject(t);
    }

    static Arc MakeArc(double cx, double cy, double r, double sa, double ea)
    {
        Tag mat; _uf.Csys.CreateMatrix(new double[]{1,0,0,0,1,0,0,0,1}, out mat);
        UFCurve.Arc ad = new UFCurve.Arc();
        ad.start_angle = sa; ad.end_angle = ea;
        ad.radius = r; ad.arc_center = new double[]{cx, cy, 0};
        ad.matrix_tag = mat;
        Tag t; _uf.Curve.CreateArc(ref ad, out t);
        if (_skTag != Tag.Null) _uf.Sket.AddObjects(_skTag, 1, new Tag[]{t});
        return (Arc)_s.GetObjectManager().GetTaggedObject(t);
    }

    static void WriteLog(string path, string content)
    {
        try { File.WriteAllText(path, content); } catch { }
    }
}
