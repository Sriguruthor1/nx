using System;
using System.Collections.Generic;
using NXCadAgent.Core;

namespace NXCadAgent.Core.Interfaces
{
    /// <summary>
    /// STEP 1: Interface Abstraction for Workflow Engine
    /// Enables testability and multiple implementations
    /// </summary>
    public interface IWorkflowEngine
    {
        /// <summary>
        /// Parse multi-step command into actions
        /// </summary>
        List<CadAction> ParseMultiStepCommand(string command);

        /// <summary>
        /// Execute workflow from actions
        /// </summary>
        WorkflowResult ExecuteWorkflow(List<CadAction> actions, string workflowName = "Workflow");

        /// <summary>
        /// Get current workflow state
        /// </summary>
        WorkflowState CurrentState { get; }

        /// <summary>
        /// Clear executed features cache
        /// </summary>
        void ClearExecutedFeatures();

        /// <summary>
        /// Get feedback messages
        /// </summary>
        List<string> GetFeedback();
    }
}
