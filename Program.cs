using System;
using NXCadAgent.UI;
using NXCadAgent.Core;

namespace NXCadAgent
{
    /// <summary>
    /// Main Program - Entry point for NX CAD Agent
    /// Launches production UI with all features
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                Logger.Log("NX CAD Agent starting...");

                // Create and start production UI
                var ui = new ProductionUI();
                ui.Start();

                Logger.Log("NX CAD Agent stopped.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Fatal error: {ex.Message}");
                Console.WriteLine("Press Enter to exit...");
                Console.ReadLine();
            }
        }
    }
}
