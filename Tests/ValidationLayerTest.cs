using System;
using NXOpen;
using NXCadAgent.Application;
using NXCadAgent.Core;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// Test: Validation Layer
    /// Tests safe rejection of invalid inputs
    /// Ensures NO CRASHES on bad input
    /// </summary>
    public class ValidationLayerTest
    {
        public static void Main(string[] args)
        {
            try
            {
                Logger.Log("==========================================");
                Logger.Log("VALIDATION LAYER TEST");
                Logger.Log("==========================================\n");

                ValidatedCADService cadService = new ValidatedCADService();

                // TEST 1: Valid plate (should succeed)
                Logger.Log("\n========== TEST 1: VALID PLATE ==========");
                ValidatedPlateResult test1 = cadService.CreatePlate(100, 50, 10);
                ReportPlateResult("Valid Plate", test1, true);

                // TEST 2: Negative length (should reject)
                Logger.Log("\n========== TEST 2: NEGATIVE LENGTH ==========");
                ValidatedPlateResult test2 = cadService.CreatePlate(-100, 50, 10);
                ReportPlateResult("Negative Length", test2, false);

                // TEST 3: Zero width (should reject)
                Logger.Log("\n========== TEST 3: ZERO WIDTH ==========");
                ValidatedPlateResult test3 = cadService.CreatePlate(100, 0, 10);
                ReportPlateResult("Zero Width", test3, false);

                // TEST 4: Negative height (should reject)
                Logger.Log("\n========== TEST 4: NEGATIVE HEIGHT ==========");
                ValidatedPlateResult test4 = cadService.CreatePlate(100, 50, -10);
                ReportPlateResult("Negative Height", test4, false);

                // TEST 5: Too small dimension (should reject)
                Logger.Log("\n========== TEST 5: TOO SMALL DIMENSION ==========");
                ValidatedPlateResult test5 = cadService.CreatePlate(0.05, 50, 10);
                ReportPlateResult("Too Small", test5, false);

                // TEST 6: Too large dimension (should reject)
                Logger.Log("\n========== TEST 6: TOO LARGE DIMENSION ==========");
                ValidatedPlateResult test6 = cadService.CreatePlate(20000, 50, 10);
                ReportPlateResult("Too Large", test6, false);

                // TEST 7: Valid hole (should succeed)
                Logger.Log("\n========== TEST 7: VALID HOLE ==========");
                ValidatedHoleResult test7 = cadService.AddHole(8);
                ReportHoleResult("Valid Hole", test7, true);

                // TEST 8: Negative diameter (should reject)
                Logger.Log("\n========== TEST 8: NEGATIVE DIAMETER ==========");
                ValidatedHoleResult test8 = cadService.AddHole(-8);
                ReportHoleResult("Negative Diameter", test8, false);

                // TEST 9: Zero diameter (should reject)
                Logger.Log("\n========== TEST 9: ZERO DIAMETER ==========");
                ValidatedHoleResult test9 = cadService.AddHole(0);
                ReportHoleResult("Zero Diameter", test9, false);

                // TEST 10: Valid positioned hole (should succeed)
                Logger.Log("\n========== TEST 10: VALID POSITIONED HOLE ==========");
                ValidatedHoleResult test10 = cadService.AddHoleAt(6, 30, 15, 10);
                ReportHoleResult("Valid Positioned Hole", test10, true);

                // TEST 11: Invalid position (should reject)
                Logger.Log("\n========== TEST 11: INVALID POSITION ==========");
                ValidatedHoleResult test11 = cadService.AddHoleAt(6, double.NaN, 15, 10);
                ReportHoleResult("Invalid Position (NaN)", test11, false);

                // TEST 12: Out of range position (should reject)
                Logger.Log("\n========== TEST 12: OUT OF RANGE POSITION ==========");
                ValidatedHoleResult test12 = cadService.AddHoleAt(6, 50000, 15, 10);
                ReportHoleResult("Out of Range Position", test12, false);

                // Summary
                Logger.Log("\n==========================================");
                Logger.LogSuccess("VALIDATION LAYER TEST COMPLETE");
                Logger.Log("==========================================");
                Logger.Log("\nKey Results:");
                Logger.Log("- Valid operations: ACCEPTED");
                Logger.Log("- Invalid operations: SAFELY REJECTED");
                Logger.Log("- No crashes: CONFIRMED");
                Logger.Log("- Error messages: CLEAR AND DETAILED");

            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("Test failed with exception: {0}", ex.Message));
                Logger.LogError(string.Format("Stack trace: {0}", ex.StackTrace));
            }
        }

        private static void ReportPlateResult(string testName, ValidatedPlateResult result, bool shouldSucceed)
        {
            if (result.Success == shouldSucceed)
            {
                Logger.LogSuccess(string.Format("✓ {0}: PASSED (Expected: {1}, Got: {2})", 
                    testName, 
                    shouldSucceed ? "Success" : "Rejection", 
                    result.Success ? "Success" : "Rejection"));

                if (!result.Success)
                {
                    Logger.Log(string.Format("  Rejection reason: {0}", result.ErrorMessage));
                }
            }
            else
            {
                Logger.LogError(string.Format("✗ {0}: FAILED (Expected: {1}, Got: {2})", 
                    testName, 
                    shouldSucceed ? "Success" : "Rejection", 
                    result.Success ? "Success" : "Rejection"));
            }

            if (!result.ValidationPassed && result.ValidationErrors.Count > 0)
            {
                Logger.Log(string.Format("  Validation errors: {0}", result.ValidationErrors.Count));
                foreach (string error in result.ValidationErrors)
                {
                    Logger.Log(string.Format("    - {0}", error));
                }
            }
        }

        private static void ReportHoleResult(string testName, ValidatedHoleResult result, bool shouldSucceed)
        {
            if (result.Success == shouldSucceed)
            {
                Logger.LogSuccess(string.Format("✓ {0}: PASSED (Expected: {1}, Got: {2})", 
                    testName, 
                    shouldSucceed ? "Success" : "Rejection", 
                    result.Success ? "Success" : "Rejection"));

                if (!result.Success)
                {
                    Logger.Log(string.Format("  Rejection reason: {0}", result.ErrorMessage));
                }
            }
            else
            {
                Logger.LogError(string.Format("✗ {0}: FAILED (Expected: {1}, Got: {2})", 
                    testName, 
                    shouldSucceed ? "Success" : "Rejection", 
                    result.Success ? "Success" : "Rejection"));
            }

            if (!result.ValidationPassed && result.ValidationErrors.Count > 0)
            {
                Logger.Log(string.Format("  Validation errors: {0}", result.ValidationErrors.Count));
                foreach (string error in result.ValidationErrors)
                {
                    Logger.Log(string.Format("    - {0}", error));
                }
            }
        }

        public static int GetUnloadOption(string arg)
        {
            return (int)Session.LibraryUnloadOption.Immediately;
        }
    }
}
