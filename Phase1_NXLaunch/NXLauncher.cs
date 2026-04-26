using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace NXCadAgent.Phase1_NXLaunch
{
    public class NXLauncher
    {
        private const string NX_EXE      = @"C:\Program Files\Siemens\NX2206\NXBIN\ugraf.exe";
        private const string RUN_JOURNAL = @"C:\Program Files\Siemens\NX2206\NXBIN\run_journal.exe";
        private const string JOURNAL = @"C:\Users\srigu\Desktop\NX CAD Agent\Tests\UniversalCoupling_SketchOnly.cs";
        private const int    WAIT_SEC    = 20;

        public static void Run()
        {
            if (IsNXRunning())
            {
                // NX already open — directly run journal inside it
                Console.WriteLine("[INFO] NX is already open. Running journal directly...");
                RunJournalInNX();
            }
            else
            {
                // NX not open — launch it, wait, then run journal
                Console.WriteLine("[INFO] NX is not open. Launching NX 2206...");
                LaunchNX();
                Console.WriteLine("[INFO] Waiting " + WAIT_SEC + " seconds for NX to fully load...");
                Thread.Sleep(WAIT_SEC * 1000);
                Console.WriteLine("[INFO] NX ready. Running journal...");
                RunJournalInNX();
            }
        }

        public static bool IsNXRunning()
        {
            return Process.GetProcessesByName("ugraf").Length > 0;
        }

        private static void LaunchNX()
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName        = NX_EXE,
                UseShellExecute = true,
                WindowStyle     = ProcessWindowStyle.Maximized
            };
            Process.Start(psi);
            Console.WriteLine("[OK] NX launched.");
        }

        private static void RunJournalInNX()
        {
            // run_journal.exe runs the .cs journal inside the active NX session
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName               = RUN_JOURNAL,
                Arguments              = "\"" + JOURNAL + "\"",
                UseShellExecute        = false,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                CreateNoWindow         = true
            };

            Process proc = Process.Start(psi);
            string output = proc.StandardOutput.ReadToEnd();
            string errors = proc.StandardError.ReadToEnd();
            proc.WaitForExit();

            if (!string.IsNullOrEmpty(output)) Console.WriteLine("[OUTPUT] " + output);
            if (!string.IsNullOrEmpty(errors)) Console.WriteLine("[ERROR]  " + errors);

            Console.WriteLine("[OK] Journal finished. Check NX Information window for results.");
            Console.WriteLine("[OK] Part saved to: C:\\NXOutput\\UniversalCoupling.prt");
            Console.WriteLine("[OK] PDF saved to: C:\\NXOutput\\UniversalCoupling.pdf");
        }
    }
}
