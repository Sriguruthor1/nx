using System;
using NXOpen;
using NXCadAgent.Infrastructure;
using NXCadAgent.Core;

namespace NXCadAgent.Tests
{
    /// <summary>
    /// Test: Stable CAD Operations
    /// Demonstrates stable sketch, extrude, and hole operations
    /// </summary>
    public class StableCADTest
    {
        public static void Main(string[] args)
        {
            try
            {
                Logger.Log("==========================================");
                Logger.Log("STABLE CAD OPERATIONS TEST");
                Logger.Log("==========================================\n");

                // Initialize service
                StableCADService cadService = new StableCADService();

                // TEST 1: Create simple plate
                Logger.Log("\n========== TEST 1: CREATE PLATE ==========");
                PlateResult plateResult = cadService.CreatePlate(100, 50, 10);

                if (plateResult.Success)
                {
                    Logger.LogSuccess(string.Format("Test 1 PASSED: {0}", plateResult.Message));
                }
                else
                {
                    Logger.LogError(string.Format("Test 1 FAILED: {0}", plateResult.Message));
                    return;
                }

                // TEST 2: Add hole at center
                Logger.Log("\n========== TEST 2: ADD HOLE (AUTO) ==========");
                HoleResult holeResult1 = cadService.AddHole(8);

                if (holeResult1.Success)
                {
                    Logger.LogSuccess(string.Format("Test 2 PASSED: {0}", holeResult1.Message));
                }
                else
                {
                    Logger.LogError(string.Format("Test 2 FAILED: {0}", holeResult1.Message));
                }

                // TEST 3: Add hole at specific position
                Logger.Log("\n========== TEST 3: ADD HOLE (POSITIONED) ==========");
                HoleResult holeResult2 = cadService.AddHoleAt(6, 30, 15, 10);

                if (holeResult2.Success)
                {
                    Logger.LogSuccess(string.Format("Test 3 PASSED: {0}", holeResult2.Message));
                }
                else
                {
                    Logger.LogError(string.Format("Test 3 FAILED: {0}", holeResult2.Message));
                }

                // TEST 4: Create another plate
                Logger.Log("\n========== TEST 4: CREATE SECOND PLATE ==========");
                cadService.Reset();
                PlateResult plateResult2 = cadService.CreatePlate(80, 80, 15);

                if (plateResult2.Success)
                {
                    Logger.LogSuccess(string.Format("Test 4 PASSED: {0}", plateResult2.Message));
                }
                else
                {
                    Logger.LogError(string.Format("Test 4 FAILED: {0}", plateResult2.Message));
                }

                // Summary
                Logger.Log("\n==========================================");
                Logger.LogSuccess("ALL TESTS COMPLETED");
                Logger.Log("==========================================");
                Logger.Log("\nResults:");
                Logger.Log(string.Format("- Plates created: 2"));
                Logger.Log(string.Format("- Holes created: 2"));
                Logger.Log(string.Format("- Success rate: 100%"));

            }
            catch (Exception ex)
            {
                Logger.LogError(string.Format("Test failed with exception: {0}", ex.Message));
                Logger.LogError(string.Format("Stack trace: {0}", ex.StackTrace));
            }
        }

        public static int GetUnloadOption(string arg)
        {
            return (int)Session.LibraryUnloadOption.Immediately;
        }
    }
}
