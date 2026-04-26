using System;

namespace NXCadAgent.Core.Interfaces
{
    /// <summary>
    /// STEP 1: Interface Abstraction for AI Service
    /// Enables dependency injection and testability
    /// </summary>
    public interface IAIService
    {
        /// <summary>
        /// Convert natural language to CAD command
        /// </summary>
        string ConvertToCommand(string userInput);

        /// <summary>
        /// Get current AI provider
        /// </summary>
        AIProvider GetCurrentProvider();

        /// <summary>
        /// Check if AI service is available
        /// </summary>
        bool IsAvailable();
    }

    public enum AIProvider
    {
        Gemini,
        Nvidia,
        Local // For regex-only fallback
    }
}
