using System;
using System.Text.Json;
using System.Collections.Generic;

namespace NXCadAgent.Core
{
    /// <summary>
    /// JSON Validator - Strict validation before execution
    /// Ensures JSON is parseable and contains required fields
    /// </summary>
    public class JSONValidator
    {
        public static ValidationResult Validate(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return ValidationResult.Fail("JSON is empty");
            }

            try
            {
                // Step 1: Parse JSON
                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    JsonElement root = doc.RootElement;

                    // Step 2: Check required fields
                    if (!root.TryGetProperty("intent", out JsonElement intentElement) &&
                        !root.TryGetProperty("command_type", out intentElement))
                    {
                        return ValidationResult.Fail("Missing 'intent' or 'command_type' field");
                    }

                    string intent = intentElement.GetString();
                    if (string.IsNullOrWhiteSpace(intent))
                    {
                        return ValidationResult.Fail("Intent is empty");
                    }

                    // Step 3: Validate intent-specific requirements
                    var intentValidation = ValidateIntentRequirements(intent, root);
                    if (!intentValidation.IsValid)
                    {
                        return intentValidation;
                    }

                    // Step 4: Validate dimension values
                    var dimensionValidation = ValidateDimensions(root);
                    if (!dimensionValidation.IsValid)
                    {
                        return dimensionValidation;
                    }

                    return ValidationResult.Success();
                }
            }
            catch (JsonException ex)
            {
                return ValidationResult.Fail($"JSON parse error: {ex.Message}");
            }
            catch (Exception ex)
            {
                return ValidationResult.Fail($"Validation error: {ex.Message}");
            }
        }

        private static ValidationResult ValidateIntentRequirements(string intent, JsonElement root)
        {
            switch (intent.ToLower())
            {
                case "create_plate":
                case "create_box":
                    return ValidateRequiredFields(root, new[] { "length", "width", "height" });

                case "create_hole":
                    return ValidateRequiredFields(root, new[] { "diameter" });

                case "create_cylinder":
                    return ValidateRequiredFields(root, new[] { "diameter", "height" });

                case "sketch_rectangle":
                    return ValidateRequiredFields(root, new[] { "length", "width" });

                case "extrude":
                    return ValidateRequiredFields(root, new[] { "height" });

                case "create_fillet":
                case "create_chamfer":
                    return ValidateRequiredFields(root, new[] { "radius" });

                case "create_pattern":
                    // Pattern can use length/width for counts
                    return ValidationResult.Success();

                default:
                    // Unknown intent - allow but warn
                    return ValidationResult.Success();
            }
        }

        private static ValidationResult ValidateRequiredFields(JsonElement root, string[] requiredFields)
        {
            List<string> missing = new List<string>();

            foreach (string field in requiredFields)
            {
                if (!root.TryGetProperty(field, out _))
                {
                    missing.Add(field);
                }
            }

            if (missing.Count > 0)
            {
                return ValidationResult.Fail($"Missing required fields: {string.Join(", ", missing)}");
            }

            return ValidationResult.Success();
        }

        private static ValidationResult ValidateDimensions(JsonElement root)
        {
            string[] dimensionFields = { "length", "width", "height", "diameter", "radius" };

            foreach (string field in dimensionFields)
            {
                if (root.TryGetProperty(field, out JsonElement element))
                {
                    if (element.ValueKind == JsonValueKind.Number)
                    {
                        double value = element.GetDouble();

                        if (double.IsNaN(value) || double.IsInfinity(value))
                        {
                            return ValidationResult.Fail($"Field '{field}' has invalid value (NaN/Infinity)");
                        }

                        if (value < 0)
                        {
                            return ValidationResult.Fail($"Field '{field}' cannot be negative ({value})");
                        }
                    }
                    else if (element.ValueKind != JsonValueKind.Null)
                    {
                        return ValidationResult.Fail($"Field '{field}' must be a number");
                    }
                }
            }

            return ValidationResult.Success();
        }

        public static bool IsValidJSON(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return false;

            try
            {
                using (JsonDocument.Parse(json))
                {
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static string GetValidationSummary(string json)
        {
            var result = Validate(json);
            return result.IsValid ? "Valid JSON" : $"Invalid: {result.Message}";
        }
    }

    public class ValidationResult
    {
        public bool IsValid { get; private set; }
        public string Message { get; private set; }

        private ValidationResult(bool isValid, string message)
        {
            IsValid = isValid;
            Message = message ?? string.Empty;
        }

        public static ValidationResult Success() => new ValidationResult(true, string.Empty);
        public static ValidationResult Fail(string message) => new ValidationResult(false, message);
    }
}
