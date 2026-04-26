using System;
using System.Collections.Generic;
using System.Text;
using NXCadAgent.Core;

namespace NXCadAgent.UI
{
    /// <summary>
    /// Error Panel - Comprehensive error display and troubleshooting
    /// Shows errors with context, suggestions, and history
    /// </summary>
    public class ErrorPanel
    {
        private readonly CommandHistory _history;
        private readonly List<ErrorEntry> _recentErrors;
        private readonly int _maxErrors;

        public ErrorPanel(int maxErrors = 20)
        {
            _history = CommandHistory.Instance;
            _recentErrors = new List<ErrorEntry>();
            _maxErrors = maxErrors;
        }

        public void RecordError(string errorMessage, string context, string suggestion = null)
        {
            var entry = new ErrorEntry
            {
                Timestamp = DateTime.Now,
                ErrorMessage = errorMessage,
                Context = context,
                Suggestion = suggestion
            };

            _recentErrors.Add(entry);

            if (_recentErrors.Count > _maxErrors)
            {
                _recentErrors.RemoveAt(0);
            }
        }

        public string GetErrorDisplay()
        {
            var builder = new StringBuilder();

            builder.AppendLine("┌─ ERRORS ──────────────────────────────────────────────────┐");

            var failedCommands = _history.GetFailed();
            
            if (failedCommands.Count == 0)
            {
                builder.AppendLine("│ No errors recorded                                        │");
            }
            else
            {
                var lastError = failedCommands[failedCommands.Count - 1];
                builder.AppendLine($"│ Last Error: {TruncateText(lastError.ErrorMessage, 45).PadRight(45)} │");
                builder.AppendLine($"│ Command: {TruncateText(lastError.UserInput, 48).PadRight(48)} │");
                builder.AppendLine($"│ Time: {lastError.Timestamp:HH:mm:ss}".PadRight(60) + "│");
            }

            builder.AppendLine("└───────────────────────────────────────────────────────────┘");

            return builder.ToString();
        }

        public string GetDetailedErrorDisplay()
        {
            var builder = new StringBuilder();

            builder.AppendLine("╔═══════════════════════════════════════════════════════════╗");
            builder.AppendLine("║                     ERROR DETAILS                         ║");
            builder.AppendLine("╚═══════════════════════════════════════════════════════════╝");
            builder.AppendLine();

            var lastError = _history.GetFailed().LastOrDefault();

            if (lastError == null)
            {
                builder.AppendLine("No errors to display.");
                return builder.ToString();
            }

            builder.AppendLine("═══════════════════════════════════════════════════════════");
            builder.AppendLine("❌ ERROR");
            builder.AppendLine("═══════════════════════════════════════════════════════════");
            builder.AppendLine();
            builder.AppendLine($"Time: {lastError.Timestamp:yyyy-MM-dd HH:mm:ss}");
            builder.AppendLine($"Command: {lastError.UserInput}");
            builder.AppendLine($"Intent: {lastError.Intent}");
            builder.AppendLine();
            builder.AppendLine("Error Message:");
            builder.AppendLine(WrapText(lastError.ErrorMessage, 60));
            builder.AppendLine();

            // Get suggestion based on error
            string suggestion = GetSuggestionForError(lastError.ErrorMessage);
            if (!string.IsNullOrEmpty(suggestion))
            {
                builder.AppendLine("💡 Suggestion:");
                builder.AppendLine(WrapText(suggestion, 60));
                builder.AppendLine();
            }

            builder.AppendLine("═══════════════════════════════════════════════════════════");

            return builder.ToString();
        }

        public string GetErrorHistory()
        {
            var builder = new StringBuilder();

            builder.AppendLine("╔═══════════════════════════════════════════════════════════╗");
            builder.AppendLine("║                    ERROR HISTORY                          ║");
            builder.AppendLine("╚═══════════════════════════════════════════════════════════╝");
            builder.AppendLine();

            var failedCommands = _history.GetFailed();

            if (failedCommands.Count == 0)
            {
                builder.AppendLine("No errors recorded.");
                return builder.ToString();
            }

            builder.AppendLine($"Total Errors: {failedCommands.Count}");
            builder.AppendLine();

            // Show last 10 errors
            var recent = failedCommands.Count > 10
                ? failedCommands.GetRange(failedCommands.Count - 10, 10)
                : failedCommands;

            foreach (var error in recent)
            {
                builder.AppendLine($"[{error.Timestamp:HH:mm:ss}] {error.GetShortSummary()}");
                builder.AppendLine($"  Error: {TruncateText(error.ErrorMessage, 55)}");
                builder.AppendLine();
            }

            return builder.ToString();
        }

        public string GetErrorSummary()
        {
            var failedCommands = _history.GetFailed();
            
            if (failedCommands.Count == 0)
                return "No errors";

            var lastError = failedCommands[failedCommands.Count - 1];
            return $"Last error: {TruncateText(lastError.ErrorMessage, 40)} ({lastError.Timestamp:HH:mm:ss})";
        }

        public string GetTroubleshootingGuide(string errorMessage)
        {
            var builder = new StringBuilder();

            builder.AppendLine("╔═══════════════════════════════════════════════════════════╗");
            builder.AppendLine("║                 TROUBLESHOOTING GUIDE                     ║");
            builder.AppendLine("╚═══════════════════════════════════════════════════════════╝");
            builder.AppendLine();

            string category = CategorizeError(errorMessage);
            
            builder.AppendLine($"Error Category: {category}");
            builder.AppendLine();
            builder.AppendLine("Common Causes:");
            builder.AppendLine(GetCommonCauses(category));
            builder.AppendLine();
            builder.AppendLine("Solutions:");
            builder.AppendLine(GetSolutions(category));
            builder.AppendLine();
            builder.AppendLine("Prevention:");
            builder.AppendLine(GetPrevention(category));

            return builder.ToString();
        }

        private string CategorizeError(string errorMessage)
        {
            string lower = errorMessage.ToLower();

            if (lower.Contains("json") || lower.Contains("parse"))
                return "JSON/Parsing Error";
            if (lower.Contains("timeout"))
                return "Timeout Error";
            if (lower.Contains("dimension") || lower.Contains("invalid") || lower.Contains("negative"))
                return "Invalid Input";
            if (lower.Contains("session") || lower.Contains("work part"))
                return "NX State Error";
            if (lower.Contains("locked") || lower.Contains("busy"))
                return "Resource Busy";
            
            return "General Error";
        }

        private string GetSuggestionForError(string errorMessage)
        {
            string category = CategorizeError(errorMessage);

            return category switch
            {
                "JSON/Parsing Error" => "Try rephrasing your command in simpler terms. Example: 'create plate 100x50x10'",
                "Timeout Error" => "The operation took too long. Try breaking it into smaller steps or increase timeout settings.",
                "Invalid Input" => "Check that all dimensions are positive numbers between 0.001 and 10000.",
                "NX State Error" => "Ensure NX is running with an active part file open.",
                "Resource Busy" => "Wait a moment and try again. NX may be processing another operation.",
                _ => "Review the error message and try again. Check the command history for successful examples."
            };
        }

        private string GetCommonCauses(string category)
        {
            return category switch
            {
                "JSON/Parsing Error" => "  • AI returned malformed JSON\n  • Ambiguous command phrasing\n  • Missing dimension values",
                "Timeout Error" => "  • Operation too complex\n  • System under heavy load\n  • Timeout setting too low",
                "Invalid Input" => "  • Negative dimensions\n  • Values out of range\n  • Missing required parameters",
                "NX State Error" => "  • No part file open\n  • Part not fully loaded\n  • NX session not active",
                "Resource Busy" => "  • Another operation in progress\n  • NX updating display\n  • File system locked",
                _ => "  • Various possible causes\n  • Check error message for details"
            };
        }

        private string GetSolutions(string category)
        {
            return category switch
            {
                "JSON/Parsing Error" => "  1. Use simple, clear commands\n  2. Include all required dimensions\n  3. Follow examples from history",
                "Timeout Error" => "  1. Break into smaller operations\n  2. Increase timeout in config\n  3. Close unnecessary applications",
                "Invalid Input" => "  1. Use positive numbers only\n  2. Keep dimensions in range (0.001-10000)\n  3. Verify all required fields",
                "NX State Error" => "  1. Open a part file in NX\n  2. Make it the active work part\n  3. Ensure NX is fully loaded",
                "Resource Busy" => "  1. Wait 5-10 seconds\n  2. Retry the operation\n  3. Check for background processes",
                _ => "  1. Review error message carefully\n  2. Check command syntax\n  3. Consult documentation"
            };
        }

        private string GetPrevention(string category)
        {
            return category switch
            {
                "JSON/Parsing Error" => "  • Use consistent command format\n  • Test with simple commands first",
                "Timeout Error" => "  • Plan complex operations in steps\n  • Monitor system resources",
                "Invalid Input" => "  • Validate inputs before submission\n  • Use reasonable dimension values",
                "NX State Error" => "  • Always work with an open part\n  • Save work regularly",
                "Resource Busy" => "  • Avoid rapid command submission\n  • Wait for operations to complete",
                _ => "  • Follow best practices\n  • Learn from successful commands"
            };
        }

        private string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Length > maxLength
                ? text.Substring(0, maxLength - 3) + "..."
                : text;
        }

        private string WrapText(string text, int maxWidth)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            var words = text.Split(' ');
            var lines = new List<string>();
            var currentLine = new StringBuilder();

            foreach (var word in words)
            {
                if (currentLine.Length + word.Length + 1 > maxWidth)
                {
                    if (currentLine.Length > 0)
                    {
                        lines.Add(currentLine.ToString());
                        currentLine.Clear();
                    }
                }

                if (currentLine.Length > 0)
                    currentLine.Append(" ");

                currentLine.Append(word);
            }

            if (currentLine.Length > 0)
                lines.Add(currentLine.ToString());

            return string.Join("\n", lines);
        }

        public bool HasErrors()
        {
            return _history.GetFailureCount() > 0;
        }

        public int GetErrorCount()
        {
            return _history.GetFailureCount();
        }

        public void ClearErrors()
        {
            _recentErrors.Clear();
        }
    }

    public class ErrorEntry
    {
        public DateTime Timestamp { get; set; }
        public string ErrorMessage { get; set; }
        public string Context { get; set; }
        public string Suggestion { get; set; }
    }
}
