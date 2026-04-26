using System;
using System.Collections.Generic;
using System.Text;

namespace NXCadAgent.UI
{
    /// <summary>
    /// Config Panel - System configuration and settings management
    /// Allows users to adjust timeouts, AI settings, and display preferences
    /// </summary>
    public class ConfigPanel
    {
        private readonly Dictionary<string, ConfigSetting> _settings;

        public ConfigPanel()
        {
            _settings = new Dictionary<string, ConfigSetting>();
            InitializeDefaultSettings();
        }

        private void InitializeDefaultSettings()
        {
            // Execution Settings
            AddSetting("StepTimeout", 30000, "Timeout per step (ms)", 1000, 300000);
            AddSetting("MaxRetries", 3, "Maximum retry attempts", 0, 10);
            AddSetting("RetryDelay", 100, "Initial retry delay (ms)", 50, 5000);

            // AI Settings
            AddSetting("UseAI", 1, "Use AI parsing (1=yes, 0=no)", 0, 1);
            AddSetting("AITimeout", 10000, "AI response timeout (ms)", 1000, 60000);

            // Display Settings
            AddSetting("MaxChatMessages", 50, "Max chat messages to display", 10, 200);
            AddSetting("MaxHistorySize", 100, "Max command history size", 20, 500);
            AddSetting("AutoRefresh", 1, "Auto-refresh display (1=yes, 0=no)", 0, 1);
            AddSetting("RefreshInterval", 500, "Display refresh interval (ms)", 100, 5000);

            // Validation Settings
            AddSetting("MinDimension", 0.001, "Minimum dimension value", 0.0001, 1.0);
            AddSetting("MaxDimension", 10000, "Maximum dimension value", 100, 1000000);

            // Context Settings
            AddSetting("DataExpiry", 600000, "Context data expiry (ms)", 60000, 3600000);
            AddSetting("MaxOperationHistory", 20, "Max operation history", 5, 100);
        }

        private void AddSetting(string key, double defaultValue, string description, double min, double max)
        {
            _settings[key] = new ConfigSetting
            {
                Key = key,
                Value = defaultValue,
                DefaultValue = defaultValue,
                Description = description,
                MinValue = min,
                MaxValue = max
            };
        }

        public string GetConfigDisplay()
        {
            var builder = new StringBuilder();

            builder.AppendLine("┌─ CONFIGURATION ───────────────────────────────────────────┐");
            builder.AppendLine("│                                                           │");
            builder.AppendLine("│ Execution Settings:                                       │");
            builder.AppendLine($"│   Step Timeout: {GetValue("StepTimeout")}ms".PadRight(60) + "│");
            builder.AppendLine($"│   Max Retries: {GetValue("MaxRetries")}".PadRight(60) + "│");
            builder.AppendLine("│                                                           │");
            builder.AppendLine("│ AI Settings:                                              │");
            builder.AppendLine($"│   AI Enabled: {(GetValue("UseAI") == 1 ? "Yes" : "No")}".PadRight(60) + "│");
            builder.AppendLine($"│   AI Timeout: {GetValue("AITimeout")}ms".PadRight(60) + "│");
            builder.AppendLine("│                                                           │");
            builder.AppendLine("│ Display Settings:                                         │");
            builder.AppendLine($"│   Max Chat Messages: {GetValue("MaxChatMessages")}".PadRight(60) + "│");
            builder.AppendLine($"│   Auto Refresh: {(GetValue("AutoRefresh") == 1 ? "Yes" : "No")}".PadRight(60) + "│");
            builder.AppendLine("│                                                           │");
            builder.AppendLine("└───────────────────────────────────────────────────────────┘");

            return builder.ToString();
        }

        public string GetDetailedConfigDisplay()
        {
            var builder = new StringBuilder();

            builder.AppendLine("╔═══════════════════════════════════════════════════════════╗");
            builder.AppendLine("║                    CONFIGURATION                          ║");
            builder.AppendLine("╚═══════════════════════════════════════════════════════════╝");
            builder.AppendLine();

            var categories = new Dictionary<string, List<string>>
            {
                { "Execution", new List<string> { "StepTimeout", "MaxRetries", "RetryDelay" } },
                { "AI", new List<string> { "UseAI", "AITimeout" } },
                { "Display", new List<string> { "MaxChatMessages", "MaxHistorySize", "AutoRefresh", "RefreshInterval" } },
                { "Validation", new List<string> { "MinDimension", "MaxDimension" } },
                { "Context", new List<string> { "DataExpiry", "MaxOperationHistory" } }
            };

            foreach (var category in categories)
            {
                builder.AppendLine($"═══ {category.Key} Settings ═══");
                builder.AppendLine();

                foreach (var key in category.Value)
                {
                    if (_settings.TryGetValue(key, out var setting))
                    {
                        builder.AppendLine($"  {setting.Description}");
                        builder.AppendLine($"    Current: {setting.Value}");
                        builder.AppendLine($"    Default: {setting.DefaultValue}");
                        builder.AppendLine($"    Range: {setting.MinValue} - {setting.MaxValue}");
                        builder.AppendLine();
                    }
                }
            }

            return builder.ToString();
        }

        public double GetValue(string key)
        {
            return _settings.TryGetValue(key, out var setting) ? setting.Value : 0;
        }

        public bool SetValue(string key, double value)
        {
            if (!_settings.TryGetValue(key, out var setting))
                return false;

            if (value < setting.MinValue || value > setting.MaxValue)
                return false;

            setting.Value = value;
            return true;
        }

        public void ResetToDefault(string key)
        {
            if (_settings.TryGetValue(key, out var setting))
            {
                setting.Value = setting.DefaultValue;
            }
        }

        public void ResetAllToDefaults()
        {
            foreach (var setting in _settings.Values)
            {
                setting.Value = setting.DefaultValue;
            }
        }

        public string GetSettingInfo(string key)
        {
            if (!_settings.TryGetValue(key, out var setting))
                return "Setting not found";

            return $"{setting.Description}\n" +
                   $"Current: {setting.Value}\n" +
                   $"Default: {setting.DefaultValue}\n" +
                   $"Range: {setting.MinValue} - {setting.MaxValue}";
        }

        public List<string> GetAllSettingKeys()
        {
            return new List<string>(_settings.Keys);
        }

        public Dictionary<string, double> ExportSettings()
        {
            var export = new Dictionary<string, double>();
            foreach (var kvp in _settings)
            {
                export[kvp.Key] = kvp.Value.Value;
            }
            return export;
        }

        public void ImportSettings(Dictionary<string, double> settings)
        {
            foreach (var kvp in settings)
            {
                SetValue(kvp.Key, kvp.Value);
            }
        }

        public void SaveToFile(string filePath)
        {
            var builder = new StringBuilder();
            builder.AppendLine("# NX CAD Agent Configuration");
            builder.AppendLine($"# Generated: {DateTime.Now}");
            builder.AppendLine();

            foreach (var kvp in _settings)
            {
                builder.AppendLine($"# {kvp.Value.Description}");
                builder.AppendLine($"# Range: {kvp.Value.MinValue} - {kvp.Value.MaxValue}");
                builder.AppendLine($"{kvp.Key}={kvp.Value.Value}");
                builder.AppendLine();
            }

            System.IO.File.WriteAllText(filePath, builder.ToString());
        }

        public void LoadFromFile(string filePath)
        {
            if (!System.IO.File.Exists(filePath))
                return;

            var lines = System.IO.File.ReadAllLines(filePath);
            
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                var parts = line.Split('=');
                if (parts.Length == 2)
                {
                    string key = parts[0].Trim();
                    if (double.TryParse(parts[1].Trim(), out double value))
                    {
                        SetValue(key, value);
                    }
                }
            }
        }

        public string GetQuickSettings()
        {
            return $"Timeout: {GetValue("StepTimeout")}ms | " +
                   $"Retries: {GetValue("MaxRetries")} | " +
                   $"AI: {(GetValue("UseAI") == 1 ? "On" : "Off")}";
        }

        public bool IsAIEnabled()
        {
            return GetValue("UseAI") == 1;
        }

        public int GetStepTimeout()
        {
            return (int)GetValue("StepTimeout");
        }

        public int GetMaxRetries()
        {
            return (int)GetValue("MaxRetries");
        }

        public int GetMaxChatMessages()
        {
            return (int)GetValue("MaxChatMessages");
        }

        public bool IsAutoRefreshEnabled()
        {
            return GetValue("AutoRefresh") == 1;
        }

        public int GetRefreshInterval()
        {
            return (int)GetValue("RefreshInterval");
        }
    }

    public class ConfigSetting
    {
        public string Key { get; set; }
        public double Value { get; set; }
        public double DefaultValue { get; set; }
        public string Description { get; set; }
        public double MinValue { get; set; }
        public double MaxValue { get; set; }
    }
}
