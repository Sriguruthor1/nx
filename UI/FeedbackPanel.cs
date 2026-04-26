using System;
using System.Text;
using NXCadAgent.Core;

namespace NXCadAgent.UI
{
    /// <summary>
    /// Feedback Panel - Comprehensive UI feedback display
    /// Shows execution status, history, errors, and progress
    /// </summary>
    public class FeedbackPanel
    {
        private readonly ExecutionStatusTracker _statusTracker;
        private readonly CommandHistory _history;

        public FeedbackPanel()
        {
            _statusTracker = ExecutionStatusTracker.Instance;
            _history = CommandHistory.Instance;
        }

        public string GetFullFeedback()
        {
            var builder = new StringBuilder();

            builder.AppendLine("╔═══════════════════════════════════════════════════════════╗");
            builder.AppendLine("║              NX CAD AGENT - FEEDBACK PANEL                ║");
            builder.AppendLine("╚═══════════════════════════════════════════════════════════╝");
            builder.AppendLine();

            // Current Status
            builder.AppendLine("┌─ CURRENT STATUS ─────────────────────────────────────────┐");
            builder.AppendLine(GetStatusSection());
            builder.AppendLine("└──────────────────────────────────────────────────────────┘");
            builder.AppendLine();

            // Recent History
            builder.AppendLine("┌─ RECENT COMMANDS ────────────────────────────────────────┐");
            builder.AppendLine(GetHistorySection());
            builder.AppendLine("└──────────────────────────────────────────────────────────┘");
            builder.AppendLine();

            // Statistics
            builder.AppendLine("┌─ STATISTICS ─────────────────────────────────────────────┐");
            builder.AppendLine(GetStatisticsSection());
            builder.AppendLine("└──────────────────────────────────────────────────────────┘");

            return builder.ToString();
        }

        public string GetStatusSection()
        {
            var snapshot = _statusTracker.GetSnapshot();
            var builder = new StringBuilder();

            string statusIcon = snapshot.Status switch
            {
                OperationStatus.Idle => "⚪",
                OperationStatus.Running => "🔵",
                OperationStatus.Completed => "✅",
                OperationStatus.Failed => "❌",
                _ => "⚪"
            };

            builder.AppendLine($"  Status: {statusIcon} {snapshot.Status}");

            if (snapshot.Status != OperationStatus.Idle)
            {
                builder.AppendLine($"  Operation: {snapshot.CurrentOperation}");
                
                if (snapshot.TotalSteps > 1)
                {
                    builder.AppendLine($"  Progress: {snapshot.CompletedSteps}/{snapshot.TotalSteps} ({snapshot.ProgressPercentage:F1}%)");
                    builder.AppendLine($"  {CreateProgressBar(snapshot.ProgressPercentage)}");
                }

                builder.AppendLine($"  Elapsed: {snapshot.ElapsedTime:mm\\:ss}");

                if (!string.IsNullOrEmpty(snapshot.LastError))
                {
                    builder.AppendLine($"  Error: {snapshot.LastError}");
                }
            }

            // Recent updates
            if (snapshot.RecentUpdates.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("  Recent Updates:");
                foreach (var update in snapshot.RecentUpdates)
                {
                    builder.AppendLine($"    {update}");
                }
            }

            return builder.ToString();
        }

        public string GetHistorySection()
        {
            var recent = _history.GetRecent(5);
            var builder = new StringBuilder();

            if (recent.Count == 0)
            {
                builder.AppendLine("  No commands executed yet.");
                return builder.ToString();
            }

            foreach (var entry in recent)
            {
                builder.AppendLine($"  {entry.GetShortSummary()}");
            }

            return builder.ToString();
        }

        public string GetStatisticsSection()
        {
            var builder = new StringBuilder();

            int total = _history.GetTotalCount();
            int success = _history.GetSuccessCount();
            int failed = _history.GetFailureCount();
            double successRate = _history.GetSuccessRate();

            builder.AppendLine($"  Total Commands: {total}");
            builder.AppendLine($"  Successful: {success}");
            builder.AppendLine($"  Failed: {failed}");
            builder.AppendLine($"  Success Rate: {successRate:F1}%");

            return builder.ToString();
        }

        public string GetQuickStatus()
        {
            var snapshot = _statusTracker.GetSnapshot();
            return snapshot.Status switch
            {
                OperationStatus.Idle => "Ready",
                OperationStatus.Running => $"Running: {snapshot.CurrentOperation}",
                OperationStatus.Completed => $"Completed: {snapshot.CurrentOperation}",
                OperationStatus.Failed => $"Failed: {snapshot.LastError}",
                _ => "Unknown"
            };
        }

        public string GetProgressDisplay()
        {
            var snapshot = _statusTracker.GetSnapshot();
            
            if (snapshot.Status != OperationStatus.Running || snapshot.TotalSteps <= 1)
                return string.Empty;

            return ErrorDisplay.FormatProgressUpdate(
                snapshot.CompletedSteps,
                snapshot.TotalSteps,
                snapshot.CurrentOperation
            );
        }

        public string GetLastError()
        {
            var lastEntry = _history.GetLast();
            
            if (lastEntry == null || lastEntry.Success)
                return "No errors";

            return ErrorDisplay.FormatError(lastEntry.ErrorMessage, lastEntry.Intent);
        }

        public string GetHistorySummary()
        {
            return _history.GetSummary();
        }

        private string CreateProgressBar(double percentage, int width = 40)
        {
            int filled = (int)(percentage / 100.0 * width);
            int empty = width - filled;

            return "[" + new string('█', filled) + new string('░', empty) + "]";
        }

        public void DisplayToConsole()
        {
            Console.Clear();
            Console.WriteLine(GetFullFeedback());
        }

        public void DisplayQuickStatus()
        {
            Console.WriteLine(GetQuickStatus());
        }

        public void DisplayError(string errorMessage, string context = null)
        {
            Console.WriteLine(ErrorDisplay.FormatError(errorMessage, context));
        }

        public void DisplaySuccess(string message)
        {
            Console.WriteLine(ErrorDisplay.FormatSuccess(message));
        }

        public void DisplayWarning(string message)
        {
            Console.WriteLine(ErrorDisplay.FormatWarning(message));
        }

        public void DisplayInfo(string message)
        {
            Console.WriteLine(ErrorDisplay.FormatInfo(message));
        }
    }
}
