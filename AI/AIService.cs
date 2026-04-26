using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NXCadAgent.Core;
using NXCadAgent.Core.Interfaces;

namespace NXCadAgent.AI
{
    /// <summary>
    /// AI Service with Auto-Switching between Gemini and NVIDIA APIs
    /// If one fails, automatically switches to the other
    /// STEP 3: Now includes response cleaning and validation
    /// PRODUCTION FIX: Implements IAIService interface
    /// </summary>
    public class AIService : IAIService
    {
        private readonly string _geminiApiKey = "AIzaSyDHKF1K_E5BH2moBLbbnGXO7xRUcQrRH5c";
        private readonly string _nvidiaApiKey = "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";
        
        private readonly string _geminiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-pro:generateContent";
        private readonly string _nvidiaUrl = "https://integrate.api.nvidia.com/v1/chat/completions";
        
        private AIProvider _currentProvider = AIProvider.Gemini;
        private readonly HttpClient _httpClient;
        private readonly AIResponseCleaner _responseCleaner; // STEP 3: Added

        public AIService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
            _responseCleaner = new AIResponseCleaner(); // STEP 3: Initialize cleaner
        }

        /// <summary>
        /// Convert natural language to CAD command with auto-switching
        /// </summary>
        public string ConvertToCommand(string userInput)
        {
            try
            {
                Logger.Log($"AI Service: Processing input: {userInput}");
                
                // Try current provider
                string result = TryConvertWithProvider(_currentProvider, userInput);
                
                if (result != null)
                {
                    Logger.LogSuccess($"AI Service: Success with {_currentProvider}");
                    return result;
                }

                // Auto-switch to other provider
                Logger.LogWarning($"AI Service: {_currentProvider} failed, switching...");
                _currentProvider = _currentProvider == AIProvider.Gemini ? AIProvider.Nvidia : AIProvider.Gemini;
                
                result = TryConvertWithProvider(_currentProvider, userInput);
                
                if (result != null)
                {
                    Logger.LogSuccess($"AI Service: Success with {_currentProvider} (after switch)");
                    return result;
                }

                // Both failed
                Logger.LogError("AI Service: Both APIs failed");
                return null;
            }
            catch (Exception ex)
            {
                Logger.LogError($"AI Service failed: {ex.Message}");
                return null;
            }
        }

        private string TryConvertWithProvider(AIProvider provider, string userInput)
        {
            try
            {
                if (provider == AIProvider.Gemini)
                {
                    return CallGeminiAPI(userInput);
                }
                else
                {
                    return CallNvidiaAPI(userInput);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"{provider} API error: {ex.Message}");
                return null;
            }
        }

        private string CallGeminiAPI(string userInput)
        {
            try
            {
                string prompt = BuildPrompt(userInput);
                
                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[]
                            {
                                new { text = prompt }
                            }
                        }
                    }
                };

                string jsonRequest = JsonConvert.SerializeObject(requestBody);
                string url = $"{_geminiUrl}?key={_geminiApiKey}";

                var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
                var response = _httpClient.PostAsync(url, content).Result;

                if (!response.IsSuccessStatusCode)
                {
                    Logger.LogError($"Gemini API error: {response.StatusCode}");
                    return null;
                }

                string responseBody = response.Content.ReadAsStringAsync().Result;
                return ExtractCommandFromGeminiResponse(responseBody);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Gemini API call failed: {ex.Message}");
                return null;
            }
        }

        private string CallNvidiaAPI(string userInput)
        {
            try
            {
                string prompt = BuildPrompt(userInput);
                
                var requestBody = new
                {
                    model = "nvidia/llama-3.1-nemotron-70b-instruct",
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content = prompt
                        }
                    },
                    temperature = 0.2,
                    max_tokens = 500
                };

                string jsonRequest = JsonConvert.SerializeObject(requestBody);

                var request = new HttpRequestMessage(HttpMethod.Post, _nvidiaUrl);
                request.Headers.Add("Authorization", $"Bearer {_nvidiaApiKey}");
                request.Content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

                var response = _httpClient.SendAsync(request).Result;

                if (!response.IsSuccessStatusCode)
                {
                    Logger.LogError($"NVIDIA API error: {response.StatusCode}");
                    return null;
                }

                string responseBody = response.Content.ReadAsStringAsync().Result;
                return ExtractCommandFromNvidiaResponse(responseBody);
            }
            catch (Exception ex)
            {
                Logger.LogError($"NVIDIA API call failed: {ex.Message}");
                return null;
            }
        }

        private string BuildPrompt(string userInput)
        {
            return $@"You are a CAD command parser. Convert the user input to a simple command format.

User input: ""{userInput}""

Rules:
- If user wants to create a plate/box/block, respond: plate <length> <width> <height>
- If user wants to create a hole, respond: hole <diameter>
- If user wants to draw a rectangle, respond: rectangle <length> <width>
- If user wants to extrude, respond: extrude <height>

Examples:
Input: ""create plate 100x50x10""
Output: plate 100 50 10

Input: ""make a hole with diameter 10""
Output: hole 10

Input: ""draw rectangle 80 by 40""
Output: rectangle 80 40

Now convert this input:
""{userInput}""

Respond with ONLY the command, nothing else.";
        }

        private string ExtractCommandFromGeminiResponse(string responseBody)
        {
            try
            {
                JObject json = JObject.Parse(responseBody);
                string text = json["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString();
                
                if (string.IsNullOrWhiteSpace(text))
                    return null;

                // STEP 3: Clean AI response before returning
                string cleaned = _responseCleaner.ExtractCommand(text);
                return cleaned;
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to parse Gemini response: {ex.Message}");
                return null;
            }
        }

        private string ExtractCommandFromNvidiaResponse(string responseBody)
        {
            try
            {
                JObject json = JObject.Parse(responseBody);
                string text = json["choices"]?[0]?["message"]?["content"]?.ToString();
                
                if (string.IsNullOrWhiteSpace(text))
                    return null;

                // STEP 3: Clean AI response before returning
                string cleaned = _responseCleaner.ExtractCommand(text);
                return cleaned;
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to parse NVIDIA response: {ex.Message}");
                return null;
            }
        }

        public AIProvider GetCurrentProvider()
        {
            return _currentProvider;
        }

        /// <summary>
        /// PRODUCTION FIX: Check if AI service is available
        /// </summary>
        public bool IsAvailable()
        {
            return !string.IsNullOrEmpty(_geminiApiKey) || !string.IsNullOrEmpty(_nvidiaApiKey);
        }
    }
}
