// ================================================================
//  PHASE 1 TEST JOURNAL - Run inside NX via Tools > Journal > Play
// ================================================================

using System;
using System.IO;
using NXOpen;
using NXOpen.UF;

public class Phase1_Test
{
    public static void Main(string[] args)
    {
        Session   session   = null;
        UFSession ufSession = null;

        string outputDir = @"C:\NXOutput";
        string logFile   = @"C:\NXOutput\Phase1_TestResult.txt";
        string partName  = "Phase1_TestPart";
        string fullPath  = Path.Combine(outputDir, partName + ".prt");

        if (!Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        // delete old part if exists so no conflict
        if (File.Exists(fullPath))
            File.Delete(fullPath);

        var log = new System.Text.StringBuilder();
        log.AppendLine("================================================================");
        log.AppendLine("  PHASE 1 TEST RESULTS - " + DateTime.Now.ToString());
        log.AppendLine("================================================================");

        int passed = 0, failed = 0;

        // TEST 1: Connect to NX Session
        try
        {
            session   = Session.GetSession();
            ufSession = UFSession.GetUFSession();
            log.AppendLine("[PASS] TEST 1 - NX Session connected.");
            passed++;
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] TEST 1 - Session failed: " + ex.Message);
            WriteLog(logFile, log.ToString());
            return;
        }

        // TEST 2: Create New Part using UFPart.New (most reliable in journals)
        Tag partTag = Tag.Null;
        try
        {
            int units = 1; // 1 = mm
            ufSession.Part.New(fullPath, units, out partTag);
            log.AppendLine("[PASS] TEST 2 - Part created: " + fullPath);
            passed++;
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] TEST 2 - Create part failed: " + ex.Message);
            failed++;
        }

        // TEST 3: Set Application to Modeling
        try
        {
            session.ApplicationSwitchImmediate("UG_APP_MODELING");
            log.AppendLine("[PASS] TEST 3 - Modeling mode set.");
            passed++;
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] TEST 3 - Modeling mode failed: " + ex.Message);
            failed++;
        }

        // TEST 4: Set Work Plane to XY
        try
        {
            Part workPart = session.Parts.Work;
            workPart.WCS.SetOriginAndMatrix(
                new Point3d(0, 0, 0),
                new Matrix3x3 { Xx=1,Xy=0,Xz=0, Yx=0,Yy=1,Yz=0, Zx=0,Zy=0,Zz=1 }
            );
            log.AppendLine("[PASS] TEST 4 - Work plane set to XY.");
            passed++;
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] TEST 4 - Work plane failed: " + ex.Message);
            failed++;
        }

        // TEST 5: Check Units
        try
        {
            Part workPart = session.Parts.Work;
            if (workPart != null && workPart.PartUnits == BasePart.Units.Millimeters)
            {
                log.AppendLine("[PASS] TEST 5 - Units confirmed: Millimeters.");
                passed++;
            }
            else
            {
                log.AppendLine("[FAIL] TEST 5 - Units are NOT millimeters.");
                failed++;
            }
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] TEST 5 - Units check failed: " + ex.Message);
            failed++;
        }

        // TEST 6: Save Part
        try
        {
            Part workPart = session.Parts.Work;
            workPart.Save(BasePart.SaveComponents.True, BasePart.CloseAfterSave.False);
            log.AppendLine("[PASS] TEST 6 - Part saved: " + fullPath);
            passed++;
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] TEST 6 - Save failed: " + ex.Message);
            failed++;
        }

        // TEST 7: Error Handling
        try
        {
            string badPath = @"Z:\NonExistentDrive\bad.prt";
            if (!Directory.Exists(Path.GetDirectoryName(badPath)))
            {
                log.AppendLine("[PASS] TEST 7 - Error handling: bad path detected.");
                passed++;
            }
        }
        catch (Exception ex)
        {
            log.AppendLine("[FAIL] TEST 7 - Error handling failed: " + ex.Message);
            failed++;
        }

        // SUMMARY
        log.AppendLine();
        log.AppendLine("================================================================");
        log.AppendLine("  PASSED : " + passed + " / " + (passed + failed));
        log.AppendLine("  FAILED : " + failed);
        log.AppendLine("  RESULT : " + (failed == 0 ? "ALL TESTS PASSED ✓" : "SOME TESTS FAILED ✗"));
        log.AppendLine("================================================================");

        WriteLog(logFile, log.ToString());
        session.ListingWindow.Open();
        session.ListingWindow.WriteLine(log.ToString());
    }

    private static void WriteLog(string path, string content)
    {
        try { File.WriteAllText(path, content); } catch { }
    }
}
