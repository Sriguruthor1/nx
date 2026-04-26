using System;
using System.Text;

namespace NXCadAgent.UI
{
    /// <summary>
    /// Error Display - User-friendly error presentation
    /// Converts technical errors to actionable user messages
    /// </summary>
    public class ErrorDisplay
    {
        public static string FormatError(string errorMessage, string context = null)
        {
            if (string.IsNullOrWhiteSpace(errorMessage))
            {
                return "An unknown error occurred.";
            }

            var builder = new StringBuilder();
            builder.AppendLine("═══════════════════════════════════════");
            builder.AppendLine("❌ ERROR");
            builder.AppendLine("═══════════════════════════════════════");

            if (!string.IsNullOrEmpty(context))
            {
                builder.AppendLine($"Context: {context}");
                builder.AppendLine();
            }

            // Categorize and format error
            string category = CategorizeError(errorMessage);
            string userMessage = TranslateToUserMessage(errorMessage, category);
            string suggestion = GetSuggestion(category);

            builder.AppendLine($"Issue: {userMessage}");
            
            if (!string.IsNullOrEmpty(suggestion))
            {
                builder.AppendLine();
                builder.AppendLine($"💡 Suggestion: {suggestion}");
            }

            builder.AppendLine("═══════════════════════════════════════");

            return builder.ToString();
        }

        public static string FormatWarning(string warningMessage)
        {
            var builder = new StringBuilder();
            builder.AppendLine("⚠ WARNING: " + warningMessage);
            return builder.ToString();
        }

        public static string FormatSuccess(string successMessage)
        {
            var builder = new StringBuilder();
            builder.AppendLine("✓ SUCCESS: " + successMessage);
            return builder.ToString();
        }

        public static string FormatInfo(string infoMessage)
        {
            return "ℹ " + infoMessage;
        }

        private static string CategorizeError(string errorMessage)
        {
            string lower = errorMessage.ToLower();

            if (lower.Contains("json") || lower.Contains("parse"))
                return "JSON_ERROR";

            if (lower.Contains("timeout"))
                return "TIMEOUT";

            if (lower.Contains("dimension") || lower.Contains("invalid") || lower.Contains("negative"))
                return "INVALID_INPUT";

            if (lower.Contains("session") || lower.Contains("work part") || lower.Contains("not loaded"))
                return "NX_STATE";

            if (lower.Contains("occurrence") || lower.Contains("prototype"))
                return "OBJECT_TYPE";

            if (lower.Contains("locked") || lower.Contains("busy"))
                return "RESOURCE_BUSY";

            if (lower.Contains("rollback") || lower.Contains("transaction"))
                return "TRANSACTION";

            return "GENERAL";
        }

        private static string TranslateToUserMessage(string technicalError, string category)
        {
            switch (category)
            {
                case "JSON_ERROR":
                    return "The AI response could not be understood. The system will retry with a simpler format.";

                case "TIMEOUT":
                    return "The operation took too long to complete and was stopped to prevent system hang.";

                case "INVALID_INPUT":
                    return ExtractDimensionError(technicalError);

                case "NX_STATE":
                    return "NX is not in a valid state. Please ensure a part file is open and active.";

                case "OBJECT_TYPE":
                    return "The selected object cannot be modified (it may be a reference or pattern instance).";

                case "RESOURCE_BUSY":
                    return "NX is currently busy with another operation. Please wait and try again.";

                case "TRANSACTION":
                    return "The operation was rolled back to prevent partial changes. No modifications were made.";

                default:
                    return SimplifyTechnicalError(technicalError);
            }
        }

        private static string ExtractDimensionError(string error)
        {
            if (error.Contains("negative"))
                return "Dimensions cannot be negative. Please use positive values.";

            if (error.Contains("NaN") || error.Contains("Infinity"))
                return "Invalid dimension value detected. Please use normal numbers.";

            if (error.Contains("below minimum"))
                return "Dimension is too small. Minimum value is 0.001mm.";

            if (error.Contains("exceeds maximum"))
                return "Dimension is too large. Maximum value is 10000mm.";

            return "Invalid dimensions provided. Please check your input values.";
        }

        private static string SimplifyTechnicalError(string error)
        {
            // Remove technical stack traces
            int stackIndex = error.IndexOf("at ");
            if (stackIndex > 0)
            {
                error = error.Substring(0, stackIndex).Trim();
            }

            // Limit length
            if (error.Length > 200)
            {
                error = error.Substring(0, 197) + "...";
            }

            return error;
        }

        private static string GetSuggestion(string category)
        {
            switch (category)
            {
                case "JSON_ERROR":
                    return "Try rephrasing your command in simpler terms.";

                case "TIMEOUT":
                    return "Try breaking the operation into smaller steps or increase timeout settings.";

                case "INVALID_INPUT":
                    return "Check that all dimensions are positive numbers between 0.001 and 10000.";

                case "NX_STATE":
                    return "Open a part file in NX and make it the active work part.";

                case "OBJECT_TYPE":
                    return "Select a different object or work with the original feature.";

                case "RESOURCE_BUSY":
                    return "Wait a moment and retry the operation.";

                case "TRANSACTION":
                    return "Review the error details and try the operation again.";

                default:
                    return "Check the command history for details and try again.";
            }
        }

        public static string FormatValidationErrors(string[] errors)
        {
            if (errors == null || errors.Length == 0)
                return string.Empty;

            var builder = new StringBuilder();
            builder.AppendLine("⚠ Validation Issues:");
            
            for (int i = 0; i < errors.Length; i++)
            {
                builder.AppendLine($"  {i + 1}. {errors[i]}");
            }

            return builder.ToString();
        }

        public static string FormatProgressUpdate(int current, int total, string message = null)
        {
            double percentage = total > 0 ? (current * 100.0 / total) : 0;
            string progressBar = CreateProgressBar(percentage);
            
            var builder = new StringBuilder();
            builder.Append($"[{progressBar}] {percentage:F0}% ({current}/{total})");
            
            if (!string.IsNullOrEmpty(message))
            {
                builder.Append($" - {message}");
            }

            return builder.ToString();
        }

        private static string CreateProgressBar(double percentage, int width = 20)
        {
            int filled = (int)(percentage / 100.0 * width);
            int empty = width - filled;

            return new string('█', filled) + new string('░', empty);
        }
    }
}
