using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NXCadAgent.Core;

namespace NXCadAgent.AI
{
    /// <summary>
    /// Enhanced AI Parsing Layer - Converts user text to structured JSON
    /// AI ONLY returns data, never executes NX operations
    /// </summary>
    public class EnhancedAIParser
    {
        private readonly AIService _aiService;
        private readonly bool _useAI;

        public EnhancedAIParser(bool useAI = true)
        {
            _useAI = useAI;
            if (_useAI)
            {
                _aiService = new AIService();
                Logger.Log("EnhancedAIParser: AI service enabled");
            }
            else
            {
                Logger.Log("EnhancedAIParser: Using fallback regex parsing only");
            }
        }

        /// <summary>
        /// Parse user text to structured JSON command
        /// Example: "create plate 100x50x10" → { intent: "create_plate", length:100, width:50, height:10 }
        /// </summary>
        public ParsedCommand ParseToJson(string userInput)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userInput))
                    throw new ArgumentException("Input cannot be empty");

                Logger.Log($"EnhancedAIParser: Parsing '{userInput}'");

                // Try AI parsing first
                if (_useAI)
                {
                    ParsedCommand aiResult = TryAIParsing(userInput);
                    if (aiResult != null && aiResult.IsValid)
                    {
                        Logger.LogSuccess($"AI parsed: {aiResult.Intent}");
                        return aiResult;
                    }
                    Logger.LogWarning("AI parsing failed, using fallback");
                }

                // Fallback to regex parsing
                ParsedCommand fallbackResult = FallbackParsing(userInput);
                Logger.LogSuccess($"Fallback parsed: {fallbackResult.Intent}");
                return fallbackResult;
            }
            catch (Exception ex)
            {
                Logger.LogError($"Parsing failed: {ex.Message}");
                return new ParsedCommand
                {
                    IsValid = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        // ============================================================
        // AI PARSING
        // ============================================================

        private ParsedCommand TryAIParsing(string userInput)
        {
            try
            {
                string prompt = BuildJsonPrompt(userInput);
                string aiResponse = _aiService.ConvertToCommand(prompt);

                if (string.IsNullOrWhiteSpace(aiResponse))
                    return null;

                // Clean AI response
                var cleaned = AIResponseCleaner.Clean(aiResponse);
                if (!cleaned.IsValid)
                {
                    Logger.LogWarning($"AI response cleaning failed: {cleaned.ErrorMessage}");
                    return null;
                }

                // Validate JSON
                var validation = JSONValidator.Validate(cleaned.CleanedText);
                if (!validation.IsValid)
                {
                    Logger.LogWarning($"JSON validation failed: {validation.Message}");
                    return null;
                }

                // Parse AI response as JSON
                return ParseJsonResponse(cleaned.CleanedText);
            }
            catch (Exception ex)
            {
                Logger.LogError($"AI parsing error: {ex.Message}");
                return null;
            }
        }

        private string BuildJsonPrompt(string userInput)
        {
            return $@"Convert this CAD command to JSON format. Return ONLY valid JSON, no explanation.

User input: ""{userInput}""

Rules:
- For plate/box/block: {{ ""intent"": ""create_plate"", ""length"": <num>, ""width"": <num>, ""height"": <num> }}
- For hole: {{ ""intent"": ""create_hole"", ""diameter"": <num> }}
- For rectangle: {{ ""intent"": ""sketch_rectangle"", ""length"": <num>, ""width"": <num> }}
- For extrude: {{ ""intent"": ""extrude"", ""height"": <num> }}

Examples:
Input: ""create plate 100x50x10""
Output: {{ ""intent"": ""create_plate"", ""length"": 100, ""width"": 50, ""height"": 10 }}

Input: ""make hole diameter 10""
Output: {{ ""intent"": ""create_hole"", ""diameter"": 10 }}

Now convert: ""{userInput}""

Return ONLY the JSON object.";
        }

        private ParsedCommand ParseJsonResponse(string jsonText)
        {
            try
            {
                // Clean response (remove markdown, extra text)
                jsonText = CleanJsonResponse(jsonText);

                JObject json = JObject.Parse(jsonText);
                
                ParsedCommand command = new ParsedCommand
                {
                    Intent = json["intent"]?.ToString(),
                    IsValid = true,
                    RawJson = jsonText
                };

                // Extract parameters based on intent
                if (json["length"] != null) command.Length = (double)json["length"];
                if (json["width"] != null) command.Width = (double)json["width"];
                if (json["height"] != null) command.Height = (double)json["height"];
                if (json["diameter"] != null) command.Diameter = (double)json["diameter"];
                if (json["radius"] != null) command.Radius = (double)json["radius"];

                // Validate
                if (string.IsNullOrEmpty(command.Intent))
                {
                    command.IsValid = false;
                    command.ErrorMessage = "Missing intent in JSON";
                }

                return command;
            }
            catch (Exception ex)
            {
                Logger.LogError($"JSON parsing failed: {ex.Message}");
                return null;
            }
        }

        private string CleanJsonResponse(string text)
        {
            // Remove markdown code blocks
            text = text.Replace("```json", "").Replace("```", "").Trim();
            
            // Find first { and last }
            int start = text.IndexOf('{');
            int end = text.LastIndexOf('}');
            
            if (start >= 0 && end > start)
            {
                text = text.Substring(start, end - start + 1);
            }

            return text.Trim();
        }

        // ============================================================
        // FALLBACK PARSING (Regex-based)
        // ============================================================

        private ParsedCommand FallbackParsing(string userInput)
        {
            string lower = userInput.ToLower().Trim();

            // Detect intent
            if (lower.Contains("plate") || lower.Contains("box") || lower.Contains("block"))
            {
                return ParsePlate(lower);
            }
            else if (lower.Contains("hole"))
            {
                return ParseHole(lower);
            }
            else if (lower.Contains("rectangle") && !lower.Contains("extrude"))
            {
                return ParseRectangle(lower);
            }
            else if (lower.Contains("extrude"))
            {
                return ParseExtrude(lower);
            }
            else
            {
                throw new ArgumentException("Unknown command. Try: 'create plate 100x50x10'");
            }
        }

        private ParsedCommand ParsePlate(string text)
        {
            double[] dims = ExtractDimensions(text, 3);
            
            if (dims == null || dims.Length < 3)
            {
                throw new ArgumentException("Plate requires 3 dimensions (length x width x height)");
            }

            return new ParsedCommand
            {
                Intent = "create_plate",
                Length = dims[0],
                Width = dims[1],
                Height = dims[2],
                IsValid = true
            };
        }

        private ParsedCommand ParseHole(string text)
        {
            double[] dims = ExtractDimensions(text, 1);
            
            if (dims == null || dims.Length < 1)
            {
                throw new ArgumentException("Hole requires diameter");
            }

            return new ParsedCommand
            {
                Intent = "create_hole",
                Diameter = dims[0],
                IsValid = true
            };
        }

        private ParsedCommand ParseRectangle(string text)
        {
            double[] dims = ExtractDimensions(text, 2);
            
            if (dims == null || dims.Length < 2)
            {
                throw new ArgumentException("Rectangle requires 2 dimensions (length x width)");
            }

            return new ParsedCommand
            {
                Intent = "sketch_rectangle",
                Length = dims[0],
                Width = dims[1],
                IsValid = true
            };
        }

        private ParsedCommand ParseExtrude(string text)
        {
            double[] dims = ExtractDimensions(text, 1);
            
            if (dims == null || dims.Length < 1)
            {
                throw new ArgumentException("Extrude requires height");
            }

            return new ParsedCommand
            {
                Intent = "extrude",
                Height = dims[0],
                IsValid = true
            };
        }

        // ============================================================
        // HELPER METHODS
        // ============================================================

        private double[] ExtractDimensions(string text, int expectedCount)
        {
            List<double> numbers = new List<double>();
            
            // Split by common separators
            string[] parts = text.Split(new[] { ' ', 'x', 'X', ',', '*' }, StringSplitOptions.RemoveEmptyEntries);
            
            foreach (string part in parts)
            {
                if (double.TryParse(part, out double value))
                {
                    numbers.Add(value);
                }
            }

            return numbers.Count >= expectedCount ? numbers.ToArray() : null;
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    /// <summary>
    /// Parsed command structure - AI output format
    /// This is ONLY data, no execution logic
    /// </summary>
    public class ParsedCommand
    {
        public string Intent { get; set; }
        public double Length { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Diameter { get; set; }
        public double Radius { get; set; }
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
        public string RawJson { get; set; }

        public ParsedCommand()
        {
            IsValid = false;
        }

        /// <summary>
        /// Convert to JSON string
        /// </summary>
        public string ToJson()
        {
            var obj = new Dictionary<string, object>
            {
                { "intent", Intent }
            };

            if (Length > 0) obj["length"] = Length;
            if (Width > 0) obj["width"] = Width;
            if (Height > 0) obj["height"] = Height;
            if (Diameter > 0) obj["diameter"] = Diameter;
            if (Radius > 0) obj["radius"] = Radius;

            return JsonConvert.SerializeObject(obj, Formatting.Indented);
        }

        /// <summary>
        /// Convert to CadCommand for execution layer
        /// </summary>
        public CadCommand ToCadCommand()
        {
            return new CadCommand
            {
                CommandType = Intent,
                Length = Length,
                Width = Width,
                Height = Height,
                Diameter = Diameter,
                Radius = Radius,
                IsValid = IsValid,
                ErrorMessage = ErrorMessage
            };
        }

        public override string ToString()
        {
            return $"Intent: {Intent}, Valid: {IsValid}";
        }
    }
}
