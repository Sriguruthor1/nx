using System;
using System.Text;
using System.Text.RegularExpressions;

namespace NXCadAgent.AI
{
    /// <summary>
    /// AI Response Cleaner - Sanitizes AI outputs to prevent system breaks
    /// Removes markdown, code blocks, explanations, and ensures valid JSON
    /// </summary>
    public class AIResponseCleaner
    {
        public static CleanedResponse Clean(string rawResponse)
        {
            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                return CleanedResponse.Fail("Empty AI response");
            }

            try
            {
                string cleaned = rawResponse.Trim();

                // Step 1: Remove markdown code blocks
                cleaned = RemoveMarkdownCodeBlocks(cleaned);

                // Step 2: Remove common AI explanations
                cleaned = RemoveAIExplanations(cleaned);

                // Step 3: Extract JSON if embedded in text
                cleaned = ExtractJSON(cleaned);

                // Step 4: Fix common JSON issues
                cleaned = FixCommonJSONIssues(cleaned);

                // Step 5: Remove trailing commas
                cleaned = RemoveTrailingCommas(cleaned);

                // Step 6: Validate structure
                if (!IsValidJSONStructure(cleaned))
                {
                    return CleanedResponse.Fail("Invalid JSON structure after cleaning");
                }

                return CleanedResponse.Success(cleaned);
            }
            catch (Exception ex)
            {
                return CleanedResponse.Fail($"Cleaning failed: {ex.Message}");
            }
        }

        private static string RemoveMarkdownCodeBlocks(string text)
        {
            // Remove ```json ... ``` or ``` ... ```
            text = Regex.Replace(text, @"```json\s*", "", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"```\s*", "", RegexOptions.IgnoreCase);
            return text;
        }

        private static string RemoveAIExplanations(string text)
        {
            // Remove common AI prefixes
            string[] prefixes = new[]
            {
                "Here is the JSON:",
                "Here's the JSON:",
                "The JSON is:",
                "JSON response:",
                "Response:",
                "Output:",
                "Result:"
            };

            foreach (var prefix in prefixes)
            {
                if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    text = text.Substring(prefix.Length).TrimStart();
                }
            }

            // Remove text after JSON ends
            int lastBrace = text.LastIndexOf('}');
            if (lastBrace > 0 && lastBrace < text.Length - 1)
            {
                text = text.Substring(0, lastBrace + 1);
            }

            return text;
        }

        private static string ExtractJSON(string text)
        {
            // Find first { and last }
            int firstBrace = text.IndexOf('{');
            int lastBrace = text.LastIndexOf('}');

            if (firstBrace >= 0 && lastBrace > firstBrace)
            {
                return text.Substring(firstBrace, lastBrace - firstBrace + 1);
            }

            return text;
        }

        private static string FixCommonJSONIssues(string json)
        {
            // Fix single quotes to double quotes
            json = json.Replace("'", "\"");

            // Fix unquoted property names (simple cases)
            json = Regex.Replace(json, @"(\{|,)\s*([a-zA-Z_][a-zA-Z0-9_]*)\s*:", "$1\"$2\":");

            // Fix True/False to true/false
            json = Regex.Replace(json, @"\bTrue\b", "true", RegexOptions.IgnoreCase);
            json = Regex.Replace(json, @"\bFalse\b", "false", RegexOptions.IgnoreCase);

            // Fix None/null
            json = Regex.Replace(json, @"\bNone\b", "null", RegexOptions.IgnoreCase);

            return json;
        }

        private static string RemoveTrailingCommas(string json)
        {
            // Remove trailing commas before } or ]
            json = Regex.Replace(json, @",\s*}", "}");
            json = Regex.Replace(json, @",\s*]", "]");
            return json;
        }

        private static bool IsValidJSONStructure(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return false;

            json = json.Trim();

            // Must start with { and end with }
            if (!json.StartsWith("{") || !json.EndsWith("}"))
                return false;

            // Check balanced braces
            int braceCount = 0;
            foreach (char c in json)
            {
                if (c == '{') braceCount++;
                if (c == '}') braceCount--;
                if (braceCount < 0) return false;
            }

            return braceCount == 0;
        }

        public static string SanitizeForDisplay(string text, int maxLength = 500)
        {
            if (string.IsNullOrEmpty(text))
                return "[Empty]";

            text = text.Trim();

            // Remove excessive whitespace
            text = Regex.Replace(text, @"\s+", " ");

            // Truncate if too long
            if (text.Length > maxLength)
            {
                text = text.Substring(0, maxLength) + "...";
            }

            return text;
        }

        public string ExtractCommand(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            // Remove markdown and extra text
            text = text.Trim();
            text = Regex.Replace(text, @"```.*?```", "", RegexOptions.Singleline);
            text = Regex.Replace(text, @"```", "");
            
            // Extract just the command line
            var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed) && !trimmed.StartsWith("#") && !trimmed.StartsWith("//"))
                {
                    return trimmed;
                }
            }

            return text.Trim();
        }
    }

    public class CleanedResponse
    {
        public bool IsValid { get; private set; }
        public string CleanedText { get; private set; }
        public string ErrorMessage { get; private set; }

        private CleanedResponse(bool isValid, string cleanedText, string errorMessage)
        {
            IsValid = isValid;
            CleanedText = cleanedText ?? string.Empty;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public static CleanedResponse Success(string cleanedText)
        {
            return new CleanedResponse(true, cleanedText, null);
        }

        public static CleanedResponse Fail(string errorMessage)
        {
            return new CleanedResponse(false, null, errorMessage);
        }
    }
}
