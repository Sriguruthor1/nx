using System;
using System.Collections.Generic;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Core: Workflow Result
    /// Contains the result of workflow execution
    /// </summary>
    public class WorkflowResult
    {
        public bool Success { get; set; }
        public string WorkflowId { get; set; }
        public int TotalSteps { get; set; }
        public int CompletedSteps { get; set; }
        public int FailedSteps { get; set; }
        public string ErrorMessage { get; set; }
        public List<string> FeedbackMessages { get; set; }
        public List<WorkflowStep> Steps { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan Duration { get; set; }

        public WorkflowResult()
        {
            FeedbackMessages = new List<string>();
            Steps = new List<WorkflowStep>();
            StartTime = DateTime.Now;
        }
    }

    /// <summary>
    /// Core: Workflow Step
    /// Represents a single step in workflow execution
    /// </summary>
    public class WorkflowStep
    {
        public int StepNumber { get; set; }
        public CadAction Action { get; set; }
        public StepStatus Status { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan Duration { get; set; }
    }

    /// <summary>
    /// Core: Step Status
    /// Status of a workflow step
    /// </summary>
    public enum StepStatus
    {
        Pending,
        Running,
        Completed,
        Failed,
        Skipped
    }

    /// <summary>
    /// Core: Workflow State
    /// Current state of workflow engine
    /// </summary>
    public enum WorkflowState
    {
        Idle,
        Parsing,
        Validating,
        Executing,
        Completed,
        Failed
    }
}
