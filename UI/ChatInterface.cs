using System;
using System.Collections.Generic;
using System.Text;
using NXCadAgent.Core;

namespace NXCadAgent.UI
{
    /// <summary>
    /// Chat Interface - User input and conversation display
    /// Provides natural language interaction with the CAD agent
    /// </summary>
    public class ChatInterface
    {
        private readonly List<ChatMessage> _messages;
        private readonly int _maxMessages;
        private string _userName;

        public ChatInterface(int maxMessages = 50, string userName = "User")
        {
            _messages = new List<ChatMessage>();
            _maxMessages = maxMessages;
            _userName = userName;
        }

        public void AddUserMessage(string message)
        {
            var msg = new ChatMessage
            {
                Sender = _userName,
                Content = message,
                Timestamp = DateTime.Now,
                Type = MessageType.User
            };

            AddMessage(msg);
        }

        public void AddAgentMessage(string message, MessageType type = MessageType.Agent)
        {
            var msg = new ChatMessage
            {
                Sender = "Agent",
                Content = message,
                Timestamp = DateTime.Now,
                Type = type
            };

            AddMessage(msg);
        }

        public void AddSystemMessage(string message)
        {
            var msg = new ChatMessage
            {
                Sender = "System",
                Content = message,
                Timestamp = DateTime.Now,
                Type = MessageType.System
            };

            AddMessage(msg);
        }

        public void AddErrorMessage(string message)
        {
            var msg = new ChatMessage
            {
                Sender = "Agent",
                Content = message,
                Timestamp = DateTime.Now,
                Type = MessageType.Error
            };

            AddMessage(msg);
        }

        public void AddSuccessMessage(string message)
        {
            var msg = new ChatMessage
            {
                Sender = "Agent",
                Content = message,
                Timestamp = DateTime.Now,
                Type = MessageType.Success
            };

            AddMessage(msg);
        }

        private void AddMessage(ChatMessage message)
        {
            _messages.Add(message);

            // Maintain max size
            if (_messages.Count > _maxMessages)
            {
                _messages.RemoveAt(0);
            }
        }

        public string GetChatDisplay(int recentCount = 10)
        {
            var builder = new StringBuilder();

            builder.AppendLine("╔═══════════════════════════════════════════════════════════╗");
            builder.AppendLine("║                    CHAT INTERFACE                         ║");
            builder.AppendLine("╚═══════════════════════════════════════════════════════════╝");
            builder.AppendLine();

            var recent = _messages.Count > recentCount 
                ? _messages.GetRange(_messages.Count - recentCount, recentCount)
                : _messages;

            foreach (var msg in recent)
            {
                builder.AppendLine(FormatMessage(msg));
            }

            builder.AppendLine();
            builder.AppendLine("─────────────────────────────────────────────────────────────");
            builder.Append("Type your command: ");

            return builder.ToString();
        }

        private string FormatMessage(ChatMessage message)
        {
            string icon = message.Type switch
            {
                MessageType.User => "👤",
                MessageType.Agent => "🤖",
                MessageType.System => "⚙️",
                MessageType.Success => "✅",
                MessageType.Error => "❌",
                MessageType.Warning => "⚠️",
                _ => "•"
            };

            string time = message.Timestamp.ToString("HH:mm:ss");
            string sender = message.Sender.PadRight(8);

            // Word wrap for long messages
            var lines = WrapText(message.Content, 50);
            var builder = new StringBuilder();

            builder.AppendLine($"[{time}] {icon} {sender} │ {lines[0]}");
            
            for (int i = 1; i < lines.Count; i++)
            {
                builder.AppendLine($"                      │ {lines[i]}");
            }

            return builder.ToString();
        }

        private List<string> WrapText(string text, int maxWidth)
        {
            var lines = new List<string>();
            var words = text.Split(' ');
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
            {
                lines.Add(currentLine.ToString());
            }

            return lines.Count > 0 ? lines : new List<string> { text };
        }

        public List<ChatMessage> GetAllMessages()
        {
            return new List<ChatMessage>(_messages);
        }

        public List<ChatMessage> GetRecent(int count)
        {
            return _messages.Count > count
                ? _messages.GetRange(_messages.Count - count, count)
                : new List<ChatMessage>(_messages);
        }

        public void Clear()
        {
            _messages.Clear();
        }

        public int GetMessageCount()
        {
            return _messages.Count;
        }

        public void SetUserName(string userName)
        {
            _userName = userName;
        }

        public string GetConversationSummary()
        {
            int userMessages = _messages.FindAll(m => m.Type == MessageType.User).Count;
            int agentMessages = _messages.FindAll(m => m.Type == MessageType.Agent).Count;
            int errors = _messages.FindAll(m => m.Type == MessageType.Error).Count;
            int successes = _messages.FindAll(m => m.Type == MessageType.Success).Count;

            return $"Messages: {_messages.Count} | User: {userMessages} | Agent: {agentMessages} | Success: {successes} | Errors: {errors}";
        }

        public void ExportToFile(string filePath)
        {
            var builder = new StringBuilder();
            builder.AppendLine("=== NX CAD Agent Chat Log ===");
            builder.AppendLine($"Exported: {DateTime.Now}");
            builder.AppendLine($"Total Messages: {_messages.Count}");
            builder.AppendLine();

            foreach (var msg in _messages)
            {
                builder.AppendLine($"[{msg.Timestamp:yyyy-MM-dd HH:mm:ss}] {msg.Sender} ({msg.Type}):");
                builder.AppendLine(msg.Content);
                builder.AppendLine();
            }

            System.IO.File.WriteAllText(filePath, builder.ToString());
        }
    }

    public class ChatMessage
    {
        public string Sender { get; set; }
        public string Content { get; set; }
        public DateTime Timestamp { get; set; }
        public MessageType Type { get; set; }

        public override string ToString()
        {
            return $"[{Timestamp:HH:mm:ss}] {Sender}: {Content}";
        }
    }

    public enum MessageType
    {
        User,
        Agent,
        System,
        Success,
        Error,
        Warning,
        Info
    }
}
