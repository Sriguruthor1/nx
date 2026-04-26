using System;

namespace NXCadAgent.Core.Errors
{
    /// <summary>
    /// STEP 8: Custom Error Classification
    /// Improves debugging clarity and error handling
    /// </summary>

    /// <summary>
    /// Base class for all CAD-related errors
    /// </summary>
    public abstract class CadException : Exception
    {
        public DateTime Timestamp { get; }
        public string Operation { get; set; }
        public ErrorSeverity Severity { get; set; }

        protected CadException(string message, ErrorSeverity severity = ErrorSeverity.Error) 
            : base(message)
        {
            Timestamp = DateTime.Now;
            Severity = severity;
        }

        protected CadException(string message, Exception innerException, ErrorSeverity severity = ErrorSeverity.Error) 
            : base(message, innerException)
        {
            Timestamp = DateTime.Now;
            Severity = severity;
        }

        public override string ToString()
        {
            return $"[{Severity}] {Operation ?? GetType().Name}: {Message}";
        }
    }

    /// <summary>
    /// Validation errors (input validation, parameter checks)
    /// </summary>
    public class ValidationError : CadException
    {
        public string ParameterName { get; set; }
        public object InvalidValue { get; set; }

        public ValidationError(string message) 
            : base(message, ErrorSeverity.Warning)
        {
        }

        public ValidationError(string parameterName, object invalidValue, string reason) 
            : base($"Validation failed for '{parameterName}': {reason}", ErrorSeverity.Warning)
        {
            ParameterName = parameterName;
            InvalidValue = invalidValue;
        }

        public ValidationError(string message, Exception innerException) 
            : base(message, innerException, ErrorSeverity.Warning)
        {
        }
    }

    /// <summary>
    /// NX execution errors (NXOpen API failures, CAD operation failures)
    /// </summary>
    public class NXExecutionError : CadException
    {
        public string NXOperation { get; set; }
        public string NXErrorCode { get; set; }

        public NXExecutionError(string message) 
            : base(message, ErrorSeverity.Error)
        {
        }

        public NXExecutionError(string nxOperation, string message) 
            : base($"NX operation '{nxOperation}' failed: {message}", ErrorSeverity.Error)
        {
            NXOperation = nxOperation;
        }

        public NXExecutionError(string message, Exception innerException) 
            : base(message, innerException, ErrorSeverity.Error)
        {
        }

        public NXExecutionError(string nxOperation, string message, string errorCode) 
            : base($"NX operation '{nxOperation}' failed: {message} (Code: {errorCode})", ErrorSeverity.Error)
        {
            NXOperation = nxOperation;
            NXErrorCode = errorCode;
        }
    }

    /// <summary>
    /// AI parsing errors (natural language parsing failures)
    /// </summary>
    public class AIParseError : CadException
    {
        public string UserInput { get; set; }
        public string AIProvider { get; set; }

        public AIParseError(string message) 
            : base(message, ErrorSeverity.Warning)
        {
        }

        public AIParseError(string userInput, string reason) 
            : base($"Failed to parse input '{userInput}': {reason}", ErrorSeverity.Warning)
        {
            UserInput = userInput;
        }

        public AIParseError(string userInput, string aiProvider, string reason) 
            : base($"AI parser ({aiProvider}) failed for '{userInput}': {reason}", ErrorSeverity.Warning)
        {
            UserInput = userInput;
            AIProvider = aiProvider;
        }

        public AIParseError(string message, Exception innerException) 
            : base(message, innerException, ErrorSeverity.Warning)
        {
        }
    }

    /// <summary>
    /// Transaction errors (rollback failures, transaction state issues)
    /// </summary>
    public class TransactionError : CadException
    {
        public string TransactionName { get; set; }
        public string State { get; set; }

        public TransactionError(string message) 
            : base(message, ErrorSeverity.Critical)
        {
        }

        public TransactionError(string transactionName, string message) 
            : base($"Transaction '{transactionName}' error: {message}", ErrorSeverity.Critical)
        {
            TransactionName = transactionName;
        }

        public TransactionError(string message, Exception innerException) 
            : base(message, innerException, ErrorSeverity.Critical)
        {
        }
    }

    /// <summary>
    /// Context errors (stale context, invalid state)
    /// </summary>
    public class ContextError : CadException
    {
        public string ContextScope { get; set; }

        public ContextError(string message) 
            : base(message, ErrorSeverity.Warning)
        {
        }

        public ContextError(string contextScope, string message) 
            : base($"Context error in scope '{contextScope}': {message}", ErrorSeverity.Warning)
        {
            ContextScope = contextScope;
        }
    }

    /// <summary>
    /// Workflow errors (workflow execution failures)
    /// </summary>
    public class WorkflowError : CadException
    {
        public string WorkflowName { get; set; }
        public int FailedStep { get; set; }

        public WorkflowError(string message) 
            : base(message, ErrorSeverity.Error)
        {
        }

        public WorkflowError(string workflowName, int failedStep, string message) 
            : base($"Workflow '{workflowName}' failed at step {failedStep}: {message}", ErrorSeverity.Error)
        {
            WorkflowName = workflowName;
            FailedStep = failedStep;
        }

        public WorkflowError(string message, Exception innerException) 
            : base(message, innerException, ErrorSeverity.Error)
        {
        }
    }

    /// <summary>
    /// Error severity levels
    /// </summary>
    public enum ErrorSeverity
    {
        Info,       // Informational, no action needed
        Warning,    // Warning, operation may continue
        Error,      // Error, operation failed but system stable
        Critical    // Critical, system may be in unstable state
    }
}
