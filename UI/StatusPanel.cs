using System;
using System.Text;
using NXCadAgent.Core;

namespace NXCadAgent.UI
{
    /// <summary>
    /// Status Panel - Real-time system status display
    /// Shows current operation, NX state, and system health
    /// </summary>
    public class StatusPanel
    {
        private readonly ExecutionStatusTracker _statusTracker;

        public StatusPanel()
        {
            _statusTracker = ExecutionStatusTracker.Instance;
        }

        public string GetStatusDisplay()
        {
            var snapshot = _statusTracker.GetSnapshot();
            var builder = new StringBuilder();

            builder.AppendLine("┌─ STATUS ──────────────────────────────────────────────────┐");
            builder.AppendLine(GetStatusLine(snapshot));
            builder.AppendLine(GetOperationLine(snapshot));
            builder.AppendLine(GetProgressLine(snapshot));
            builder.AppendLine(GetTimeLine(snapshot));
            builder.AppendLine("└───────────────────────────────────────────────────────────┘");

            return builder.ToString();
        }

        public string GetCompactStatus()
        {
            var snapshot = _statusTracker.GetSnapshot();
            string statusIcon = GetStatusIcon(snapshot.Status);
            
            if (snapshot.Status == OperationStatus.Idle)
            {
                return $"{statusIcon} Ready";
            }
            else if (snapshot.Status == OperationStatus.Running)
            {
                if (snapshot.TotalSteps > 1)
                {
                    return $"{statusIcon} {snapshot.CurrentOperation} ({snapshot.CompletedSteps}/{snapshot.TotalSteps})";
                }
                return $"{statusIcon} {snapshot.CurrentOperation}";
            }
            else if (snapshot.Status == OperationStatus.Completed)
            {
                return $"{statusIcon} Completed: {snapshot.CurrentOperation}";
            }
            else
            {
                return $"{statusIcon} Failed: {TruncateText(snapshot.LastError, 30)}";
            }
        }

        private string GetStatusLine(StatusSnapshot snapshot)
        {
            string icon = GetStatusIcon(snapshot.Status);
            string statusText = snapshot.Status.ToString().ToUpper();
            
            return $"│ Status: {icon} {statusText.PadRight(45)} │";
        }

        private string GetOperationLine(StatusSnapshot snapshot)
        {
            string operation = snapshot.Status == OperationStatus.Idle 
                ? "No active operation" 
                : snapshot.CurrentOperation ?? "Unknown";
            
            operation = TruncateText(operation, 45);
            return $"│ Operation: {operation.PadRight(45)} │";
        }

        private string GetProgressLine(StatusSnapshot snapshot)
        {
            if (snapshot.Status != OperationStatus.Running || snapshot.TotalSteps <= 1)
            {
                return $"│ Progress: {"-".PadRight(45)} │";
            }

            string progressBar = CreateProgressBar(snapshot.ProgressPercentage, 30);
            string percentage = $"{snapshot.ProgressPercentage:F0}%".PadLeft(4);
            string steps = $"({snapshot.CompletedSteps}/{snapshot.TotalSteps})".PadLeft(8);
            
            return $"│ Progress: {progressBar} {percentage} {steps} │";
        }

        private string GetTimeLine(StatusSnapshot snapshot)
        {
            if (snapshot.Status == OperationStatus.Idle)
            {
                return $"│ Time: {"-".PadRight(48)} │";
            }

            string elapsed = snapshot.ElapsedTime.ToString(@"mm\:ss");
            return $"│ Time: {elapsed.PadRight(48)} │";
        }

        private string GetStatusIcon(OperationStatus status)
        {
            return status switch
            {
                OperationStatus.Idle => "⚪",
                OperationStatus.Running => "🔵",
                OperationStatus.Completed => "✅",
                OperationStatus.Failed => "❌",
                _ => "⚪"
            };
        }

        private string CreateProgressBar(double percentage, int width)
        {
            int filled = (int)(percentage / 100.0 * width);
            int empty = width - filled;

            return "[" + new string('█', filled) + new string('░', empty) + "]";
        }

        private string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Length > maxLength 
                ? text.Substring(0, maxLength - 3) + "..." 
                : text;
        }

        public string GetDetailedStatus()
        {
            var snapshot = _statusTracker.GetSnapshot();
            var builder = new StringBuilder();

            builder.AppendLine("╔═══════════════════════════════════════════════════════════╗");
            builder.AppendLine("║                   DETAILED STATUS                         ║");
            builder.AppendLine("╚═══════════════════════════════════════════════════════════╝");
            builder.AppendLine();

            builder.AppendLine($"Status: {GetStatusIcon(snapshot.Status)} {snapshot.Status}");
            builder.AppendLine($"Operation: {snapshot.CurrentOperation ?? "None"}");
            
            if (snapshot.TotalSteps > 1)
            {
                builder.AppendLine($"Progress: {snapshot.CompletedSteps}/{snapshot.TotalSteps} ({snapshot.ProgressPercentage:F1}%)");
                builder.AppendLine($"  {CreateProgressBar(snapshot.ProgressPercentage, 40)}");
            }

            if (snapshot.Status != OperationStatus.Idle)
            {
                builder.AppendLine($"Started: {snapshot.StartTime:HH:mm:ss}");
                builder.AppendLine($"Elapsed: {snapshot.ElapsedTime:mm\\:ss}");
            }

            if (!string.IsNullOrEmpty(snapshot.LastError))
            {
                builder.AppendLine();
                builder.AppendLine("Last Error:");
                builder.AppendLine($"  {snapshot.LastError}");
            }

            if (snapshot.RecentUpdates.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("Recent Updates:");
                foreach (var update in snapshot.RecentUpdates)
                {
                    builder.AppendLine($"  {update}");
                }
            }

            return builder.ToString();
        }

        public bool IsIdle()
        {
            return _statusTracker.GetSnapshot().Status == OperationStatus.Idle;
        }

        public bool IsRunning()
        {
            return _statusTracker.GetSnapshot().Status == OperationStatus.Running;
        }

        public bool HasError()
        {
            return _statusTracker.GetSnapshot().Status == OperationStatus.Failed;
        }

        public string GetCurrentOperation()
        {
            return _statusTracker.GetSnapshot().CurrentOperation;
        }

        public double GetProgress()
        {
            return _statusTracker.GetSnapshot().ProgressPercentage;
        }
    }
}
