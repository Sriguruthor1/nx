using System;
using System.Text;
using NXCadAgent.Core;
using NXCadAgent.Application;
using NXCadAgent.AI;
using NXOpen;

namespace NXCadAgent.UI
{
    /// <summary>
    /// Production UI - Main user interface
    /// Integrates all panels with one-click execution and live feedback
    /// User-friendly CAD assistant interface
    /// </summary>
    public class ProductionUI
    {
        private readonly ChatInterface _chat;
        private readonly StatusPanel _status;
        private readonly ProgressView _progress;
        private readonly ErrorPanel _error;
        private readonly ConfigPanel _config;
        private readonly FeedbackPanel _feedback;

        private readonly EnhancedWorkflowEngine _workflow;
        private readonly CommandExecutor _executor;
        private readonly CommandHistory _history;

        private bool _isRunning;

        public ProductionUI()
        {
            // Initialize UI panels
            _chat = new ChatInterface(maxMessages: 50);
            _status = new StatusPanel();
            _progress = new ProgressView();
            _error = new ErrorPanel();
            _config = new ConfigPanel();
            _feedback = new FeedbackPanel();

            // Initialize execution components
            _workflow = new EnhancedWorkflowEngine(
                useAI: _config.IsAIEnabled(),
                stepTimeoutMs: _config.GetStepTimeout()
            );
            _executor = new CommandExecutor(
                Session.GetSession(),
                stepTimeoutMs: _config.GetStepTimeout()
            );
            _history = CommandHistory.Instance;

            _isRunning = false;
        }

        public void Start()
        {
            _isRunning = true;
            _chat.AddSystemMessage("NX CAD Agent started. Type 'help' for commands.");
            
            DisplayWelcome();
            MainLoop();
        }

        private void DisplayWelcome()
        {
            Console.Clear();
            Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                                                           ║");
            Console.WriteLine("║              NX CAD AGENT - PRODUCTION UI                 ║");
            Console.WriteLine("║                                                           ║");
            Console.WriteLine("║              User-Friendly CAD Assistant                  ║");
            Console.WriteLine("║                                                           ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine("Commands:");
            Console.WriteLine("  • Natural language: 'create plate 100x50x10'");
            Console.WriteLine("  • help     - Show all commands");
            Console.WriteLine("  • status   - Show system status");
            Console.WriteLine("  • history  - Show command history");
            Console.WriteLine("  • config   - Show configuration");
            Console.WriteLine("  • clear    - Clear screen");
            Console.WriteLine("  • exit     - Exit application");
            Console.WriteLine();
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
        }

        private void MainLoop()
        {
            while (_isRunning)
            {
                try
                {
                    DisplayMainInterface();
                    string input = GetUserInput();

                    if (string.IsNullOrWhiteSpace(input))
                        continue;

                    ProcessCommand(input);
                }
                catch (Exception ex)
                {
                    _chat.AddErrorMessage($"System error: {ex.Message}");
                    _error.RecordError(ex.Message, "MainLoop");
                }
            }
        }

        private void DisplayMainInterface()
        {
            Console.Clear();

            // Header
            Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║              NX CAD AGENT - PRODUCTION UI                 ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
            Console.WriteLine();

            // Status Panel
            Console.WriteLine(_status.GetStatusDisplay());
            Console.WriteLine();

            // Progress View (if operation in progress)
            if (_progress.IsInProgress())
            {
                Console.WriteLine(_progress.GetProgressDisplay());
                Console.WriteLine();
            }

            // Error Panel (if errors exist)
            if (_error.HasErrors())
            {
                Console.WriteLine(_error.GetErrorDisplay());
                Console.WriteLine();
            }

            // Chat Interface (recent messages)
            var recentMessages = _chat.GetRecent(5);
            if (recentMessages.Count > 0)
            {
                Console.WriteLine("┌─ RECENT CONVERSATION ─────────────────────────────────────┐");
                foreach (var msg in recentMessages)
                {
                    Console.WriteLine($"│ [{msg.Timestamp:HH:mm:ss}] {msg.Sender}: {TruncateText(msg.Content, 40).PadRight(40)} │");
                }
                Console.WriteLine("└───────────────────────────────────────────────────────────┘");
                Console.WriteLine();
            }

            // Quick stats
            Console.WriteLine($"History: {_history.GetSummary()} | {_config.GetQuickSettings()}");
            Console.WriteLine();
        }

        private string GetUserInput()
        {
            Console.Write("You: ");
            return Console.ReadLine()?.Trim();
        }

        private void ProcessCommand(string input)
        {
            _chat.AddUserMessage(input);

            string lower = input.ToLower();

            // System commands
            if (lower == "exit" || lower == "quit")
            {
                _isRunning = false;
                _chat.AddSystemMessage("Goodbye!");
                return;
            }

            if (lower == "help")
            {
                ShowHelp();
                return;
            }

            if (lower == "status")
            {
                ShowDetailedStatus();
                return;
            }

            if (lower == "history")
            {
                ShowHistory();
                return;
            }

            if (lower == "config")
            {
                ShowConfig();
                return;
            }

            if (lower == "clear")
            {
                _chat.Clear();
                return;
            }

            if (lower == "errors")
            {
                ShowErrors();
                return;
            }

            // Execute CAD command (one-click execution)
            ExecuteCADCommand(input);
        }

        private void ExecuteCADCommand(string input)
        {
            _chat.AddAgentMessage("Processing your command...", MessageType.Info);

            try
            {
                // Execute workflow with live feedback
                var result = _workflow.ExecuteWorkflow(input);

                if (result.Success)
                {
                    string message = $"✓ Completed: {result.CompletedSteps}/{result.TotalSteps} steps";
                    _chat.AddSuccessMessage(message);
                }
                else
                {
                    string message = $"✗ Failed: {result.ErrorMessage}";
                    _chat.AddErrorMessage(message);
                    _error.RecordError(result.ErrorMessage, input);
                }

                // Show result
                Console.WriteLine();
                Console.WriteLine("═══════════════════════════════════════════════════════════");
                if (result.Success)
                {
                    Console.WriteLine(ErrorDisplay.FormatSuccess(result.ToString()));
                }
                else
                {
                    Console.WriteLine(ErrorDisplay.FormatError(result.ErrorMessage, input));
                }
                Console.WriteLine("═══════════════════════════════════════════════════════════");
                Console.WriteLine();
                Console.WriteLine("Press Enter to continue...");
                Console.ReadLine();
            }
            catch (Exception ex)
            {
                _chat.AddErrorMessage($"Execution failed: {ex.Message}");
                _error.RecordError(ex.Message, input);
                
                Console.WriteLine();
                Console.WriteLine(ErrorDisplay.FormatError(ex.Message, input));
                Console.WriteLine();
                Console.WriteLine("Press Enter to continue...");
                Console.ReadLine();
            }
        }

        private void ShowHelp()
        {
            Console.Clear();
            Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                      HELP GUIDE                           ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine("═══ CAD Commands ═══");
            Console.WriteLine("  create plate 100x50x10        - Create a plate");
            Console.WriteLine("  create hole diameter 10       - Create a hole");
            Console.WriteLine("  create cylinder 20x50         - Create a cylinder");
            Console.WriteLine("  create fillet radius 5        - Create a fillet");
            Console.WriteLine("  create chamfer distance 2     - Create a chamfer");
            Console.WriteLine();
            Console.WriteLine("═══ Multi-Step Commands ═══");
            Console.WriteLine("  plate 100x50x10 with 4 holes  - Plate with holes");
            Console.WriteLine("  plate with holes and fillet   - Complex workflow");
            Console.WriteLine();
            Console.WriteLine("═══ System Commands ═══");
            Console.WriteLine("  help       - Show this help");
            Console.WriteLine("  status     - Show detailed status");
            Console.WriteLine("  history    - Show command history");
            Console.WriteLine("  config     - Show configuration");
            Console.WriteLine("  errors     - Show error history");
            Console.WriteLine("  clear      - Clear chat");
            Console.WriteLine("  exit       - Exit application");
            Console.WriteLine();
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
        }

        private void ShowDetailedStatus()
        {
            Console.Clear();
            Console.WriteLine(_status.GetDetailedStatus());
            Console.WriteLine();
            Console.WriteLine(_feedback.GetFullFeedback());
            Console.WriteLine();
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
        }

        private void ShowHistory()
        {
            Console.Clear();
            Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                   COMMAND HISTORY                         ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
            Console.WriteLine();

            var recent = _history.GetRecent(20);
            
            if (recent.Count == 0)
            {
                Console.WriteLine("No commands in history.");
            }
            else
            {
                foreach (var entry in recent)
                {
                    Console.WriteLine(entry.ToString());
                }
            }

            Console.WriteLine();
            Console.WriteLine($"Summary: {_history.GetSummary()}");
            Console.WriteLine();
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
        }

        private void ShowConfig()
        {
            Console.Clear();
            Console.WriteLine(_config.GetDetailedConfigDisplay());
            Console.WriteLine();
            Console.WriteLine("Note: Configuration can be modified in ConfigPanel");
            Console.WriteLine();
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
        }

        private void ShowErrors()
        {
            Console.Clear();
            Console.WriteLine(_error.GetErrorHistory());
            Console.WriteLine();
            
            if (_error.HasErrors())
            {
                Console.WriteLine("Show troubleshooting guide? (y/n): ");
                string response = Console.ReadLine()?.ToLower();
                
                if (response == "y" || response == "yes")
                {
                    var lastError = _history.GetFailed().LastOrDefault();
                    if (lastError != null)
                    {
                        Console.Clear();
                        Console.WriteLine(_error.GetTroubleshootingGuide(lastError.ErrorMessage));
                    }
                }
            }

            Console.WriteLine();
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
        }

        private string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Length > maxLength
                ? text.Substring(0, maxLength - 3) + "..."
                : text;
        }

        public void Stop()
        {
            _isRunning = false;
            _chat.AddSystemMessage("NX CAD Agent stopped.");
        }
    }
}
