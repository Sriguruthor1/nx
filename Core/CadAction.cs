using System;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Core: CAD Action
    /// Represents an executable CAD action in a workflow
    /// </summary>
    public class CadAction
    {
        public string Type { get; set; }
        public string Description { get; set; }
        public CadCommand Command { get; set; }
        public Action ExecuteAction { get; set; }
        public int Order { get; set; }
        public bool IsCompleted { get; set; }
        public string ErrorMessage { get; set; }

        public CadAction()
        {
            IsCompleted = false;
            Order = 0;
        }

        public CadAction(string type, string description)
        {
            Type = type;
            Description = description;
            IsCompleted = false;
            Order = 0;
        }
    }
}
