using System;

namespace NXCadAgent.Testing
{
    class TestProgram
    {
        static void Main(string[] args)
        {
            Console.WriteLine("NX CAD Agent - Enterprise Test Suite\n");

            var runner = new EnterpriseTestRunner();
            
            // Parse command line arguments
            int commandCount = 100;
            double failureRate = 0.1;

            if (args.Length > 0 && int.TryParse(args[0], out int count))
                commandCount = count;
            
            if (args.Length > 1 && double.TryParse(args[1], out double rate))
                failureRate = rate;

            Console.WriteLine($"Configuration:");
            Console.WriteLine($"  Commands: {commandCount}");
            Console.WriteLine($"  Failure Rate: {failureRate:P0}\n");

            var report = runner.RunFullTest(commandCount, failureRate);

            if (report.Passed)
            {
                Console.WriteLine("\n✓ System is ENTERPRISE READY");
                Environment.Exit(0);
            }
            else
            {
                Console.WriteLine("\n❌ System FAILED enterprise validation");
                Environment.Exit(1);
            }
        }
    }
}
