using System;
using System.Text;
using NXCadAgent.Core;

namespace NXCadAgent.UI
{
    /// <summary>
    /// Progress View - Visual progress tracking during operations
    /// Shows step-by-step progress with live updates
    /// </summary>
    public class ProgressView
    {
        private readonly ExecutionStatusTracker _statusTracker;

        public ProgressView()
        {
            _statusTracker = ExecutionStatusTracker.Instance;
        }

        public string GetProgressDisplay()
        {
            var snapshot = _statusTracker.GetSnapshot();
            var builder = new StringBuilder();

            builder.AppendLine("┌─ PROGRESS ────────────────────────────────────────────────┐");
            
            if (snapshot.Status == OperationStatus.Idle)
            {
                builder.AppendLine("│ No operation in progress                                  │");
            }
            else
            {
                builder.AppendLine(GetProgressBar(snapshot));
                builder.AppendLine(GetStepInfo(snapshot));
                builder.AppendLine(GetTimeInfo(snapshot));
            }

            builder.AppendLine("└───────────────────────────────────────────────────────────┘");

            return builder.ToString();
        }

        private string GetProgressBar(StatusSnapshot snapshot)
        {
            if (snapshot.TotalSteps <= 1)
            {
                // Indeterminate progress
                string spinner = GetSpinner();
                return $"│ {spinner} Processing...".PadRight(60) + "│";
            }

            double percentage = snapshot.ProgressPercentage;
            string bar = CreateProgressBar(percentage, 40);
            string percent = $"{percentage:F0}%".PadLeft(4);

            return $"│ {bar} {percent}                │";
        }

        private string GetStepInfo(StatusSnapshot snapshot)
        {
            if (snapshot.TotalSteps <= 1)
            {
                string operation = TruncateText(snapshot.CurrentOperation, 50);
                return $"│ {operation.PadRight(58)} │";
            }

            string stepText = $"Step {snapshot.CompletedSteps}/{snapshot.TotalSteps}";
            string operation = TruncateText(snapshot.CurrentOperation, 40);
            
            return $"│ {stepText.PadRight(15)} {operation.PadRight(43)} │";
        }

        private string GetTimeInfo(StatusSnapshot snapshot)
        {
            string elapsed = snapshot.ElapsedTime.ToString(@"mm\:ss");
            
            // Estimate remaining time
            string remaining = "-";
            if (snapshot.CompletedSteps > 0 && snapshot.TotalSteps > 1)
            {
                double avgTimePerStep = snapshot.ElapsedTime.TotalSeconds / snapshot.CompletedSteps;
                int remainingSteps = snapshot.TotalSteps - snapshot.CompletedSteps;
                int remainingSeconds = (int)(avgTimePerStep * remainingSteps);
                remaining = TimeSpan.FromSeconds(remainingSeconds).ToString(@"mm\:ss");
            }

            return $"│ Elapsed: {elapsed}  |  Remaining: ~{remaining}".PadRight(60) + "│";
        }

        public string GetCompactProgress()
        {
            var snapshot = _statusTracker.GetSnapshot();

            if (snapshot.Status != OperationStatus.Running)
                return string.Empty;

            if (snapshot.TotalSteps <= 1)
            {
                return $"{GetSpinner()} {snapshot.CurrentOperation}";
            }

            string bar = CreateProgressBar(snapshot.ProgressPercentage, 20);
            return $"{bar} {snapshot.ProgressPercentage:F0}% ({snapshot.CompletedSteps}/{snapshot.TotalSteps})";
        }

        public string GetStepByStepView()
        {
            var snapshot = _statusTracker.GetSnapshot();
            var builder = new StringBuilder();

            builder.AppendLine("╔═══════════════════════════════════════════════════════════╗");
            builder.AppendLine("║                  STEP-BY-STEP PROGRESS                    ║");
            builder.AppendLine("╚═══════════════════════════════════════════════════════════╝");
            builder.AppendLine();

            if (snapshot.RecentUpdates.Count == 0)
            {
                builder.AppendLine("No steps recorded yet.");
                return builder.ToString();
            }

            foreach (var update in snapshot.RecentUpdates)
            {
                builder.AppendLine(update.ToString());
            }

            builder.AppendLine();
            builder.AppendLine($"Overall Progress: {snapshot.ProgressPercentage:F1}%");
            builder.AppendLine(CreateProgressBar(snapshot.ProgressPercentage, 50));

            return builder.ToString();
        }

        private string CreateProgressBar(double percentage, int width)
        {
            int filled = (int)(percentage / 100.0 * width);
            int empty = width - filled;

            return "[" + new string('█', filled) + new string('░', empty) + "]";
        }

        private string GetSpinner()
        {
            string[] frames = { "⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏" };
            int index = (int)(DateTime.Now.Ticks / TimeSpan.TicksPerMillisecond / 100) % frames.Length;
            return frames[index];
        }

        private string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Length > maxLength
                ? text.Substring(0, maxLength - 3) + "..."
                : text;
        }

        public void DisplayLiveProgress(Action operation, string operationName, int totalSteps = 1)
        {
            _statusTracker.StartOperation(operationName, totalSteps);

            Console.CursorVisible = false;
            int startLine = Console.CursorTop;

            try
            {
                // Start operation in background
                var task = System.Threading.Tasks.Task.Run(operation);

                // Update display while running
                while (!task.IsCompleted)
                {
                    Console.SetCursorPosition(0, startLine);
                    Console.Write(GetProgressDisplay());
                    System.Threading.Thread.Sleep(100);
                }

                task.Wait(); // Ensure completion

                // Final update
                Console.SetCursorPosition(0, startLine);
                Console.Write(GetProgressDisplay());
            }
            finally
            {
                Console.CursorVisible = true;
            }
        }

        public bool IsInProgress()
        {
            return _statusTracker.GetSnapshot().Status == OperationStatus.Running;
        }

        public double GetCurrentProgress()
        {
            return _statusTracker.GetSnapshot().ProgressPercentage;
        }

        public string GetCurrentStep()
        {
            var snapshot = _statusTracker.GetSnapshot();
            return $"{snapshot.CompletedSteps}/{snapshot.TotalSteps}";
        }
    }
}
