using System;
using System.Collections.Generic;
using System.Text;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// STEP 6: Dry Run Engine
    /// Simulates workflow execution without calling NX
    /// Allows users to preview steps before execution
    /// </summary>
    public class DryRunEngine
    {
        private List<string> _simulationLog;

        public DryRunEngine()
        {
            _simulationLog = new List<string>();
        }

        /// <summary>
        /// Simulate workflow execution without running NX operations
        /// ENTERPRISE: Now validates step dependencies and sequences
        /// </summary>
        public DryRunResult SimulateWorkflow(List<CadAction> actions, string workflowName = "Workflow")
        {
            try
            {
                _simulationLog.Clear();
                
                AddLog($"========== DRY RUN: {workflowName} ==========");
                AddLog($"Total steps: {actions.Count}");
                AddLog($"Simulation started at: {DateTime.Now:HH:mm:ss}");
                AddLog("");

                DryRunResult result = new DryRunResult
                {
                    WorkflowName = workflowName,
                    TotalSteps = actions.Count,
                    SimulationTime = DateTime.Now
                };

                // ENTERPRISE: Validate step dependencies
                List<string> dependencyErrors = ValidateStepDependencies(actions);
                if (dependencyErrors.Count > 0)
                {
                    AddLog("⚠ DEPENDENCY ERRORS:");
                    foreach (string error in dependencyErrors)
                    {
                        AddLog($"  - {error}");
                        result.ValidationWarnings++;
                    }
                    AddLog("");
                }

                // ENTERPRISE: Validate step sequences
                List<string> sequenceErrors = ValidateStepSequences(actions);
                if (sequenceErrors.Count > 0)
                {
                    AddLog("⚠ SEQUENCE ERRORS:");
                    foreach (string error in sequenceErrors)
                    {
                        AddLog($"  - {error}");
                        result.ValidationWarnings++;
                    }
                    AddLog("");
                }

                // Simulate each step
                for (int i = 0; i < actions.Count; i++)
                {
                    CadAction action = actions[i];
                    
                    AddLog($"Step {i + 1}: {action.Type}");
                    AddLog($"  Description: {action.Description ?? "No description"}");
                    
                    // Show parameters
                    if (action.Parameters != null && action.Parameters.Count > 0)
                    {
                        AddLog("  Parameters:");
                        foreach (var param in action.Parameters)
                        {
                            AddLog($"    - {param.Key} = {param.Value}");
                        }
                    }
                    
                    // Validate parameters
                    List<string> validationIssues = ValidateAction(action);
                    if (validationIssues.Count > 0)
                    {
                        AddLog("  ⚠ Validation warnings:");
                        foreach (string issue in validationIssues)
                        {
                            AddLog($"    - {issue}");
                        }
                        result.ValidationWarnings += validationIssues.Count;
                    }
                    else
                    {
                        AddLog("  ✓ Validation passed");
                    }
                    
                    AddLog($"  Stop on error: {action.StopOnError}");
                    AddLog("");
                    
                    result.SimulatedSteps++;
                }

                AddLog("========================================");
                AddLog($"Simulation complete: {result.SimulatedSteps} steps validated");
                AddLog($"Validation warnings: {result.ValidationWarnings}");
                AddLog("");
                AddLog("NOTE: This is a DRY RUN - no actual CAD operations were performed.");
                AddLog("To execute, run the workflow without dry-run mode.");

                result.Success = true;
                result.SimulationLog = new List<string>(_simulationLog);

                return result;
            }
            catch (Exception ex)
            {
                AddLog($"ERROR: Simulation failed - {ex.Message}");
                
                return new DryRunResult
                {
                    Success = false,
                    WorkflowName = workflowName,
                    ErrorMessage = ex.Message,
                    SimulationLog = new List<string>(_simulationLog)
                };
            }
        }

        // ============================================================
        // ENTERPRISE: DEPENDENCY & SEQUENCE VALIDATION
        // ============================================================

        private List<string> ValidateStepDependencies(List<CadAction> actions)
        {
            List<string> errors = new List<string>();
            bool hasSketch = false;
            bool hasBody = false;

            for (int i = 0; i < actions.Count; i++)
            {
                CadAction action = actions[i];
                string type = action.Type.ToLower();

                if (type.Contains("extrude"))
                {
                    if (!hasSketch)
                        errors.Add($"Step {i + 1} (Extrude): Requires sketch but no sketch created yet");
                    else
                        hasBody = true;
                }
                else if (type.Contains("hole") || type.Contains("fillet") || type.Contains("chamfer"))
                {
                    if (!hasBody)
                        errors.Add($"Step {i + 1} ({action.Type}): Requires solid body but no body created yet");
                }
                else if (type.Contains("pattern"))
                {
                    if (!hasBody)
                        errors.Add($"Step {i + 1} (Pattern): Requires feature to pattern but no features created yet");
                }
                else if (type.Contains("sketch") || type.Contains("rectangle") || type.Contains("circle"))
                {
                    hasSketch = true;
                }
                else if (type.Contains("plate"))
                {
                    hasSketch = true;
                    hasBody = true;
                }
            }

            return errors;
        }

        private List<string> ValidateStepSequences(List<CadAction> actions)
        {
            List<string> errors = new List<string>();

            for (int i = 0; i < actions.Count - 1; i++)
            {
                CadAction current = actions[i];
                CadAction next = actions[i + 1];

                string currentType = current.Type.ToLower();
                string nextType = next.Type.ToLower();

                if (currentType.Contains("extrude") && nextType.Contains("sketch"))
                    errors.Add($"Steps {i + 1}-{i + 2}: Creating sketch after extrude may cause issues");

                if (currentType.Contains("hole") && nextType.Contains("extrude"))
                    errors.Add($"Steps {i + 1}-{i + 2}: Extruding after hole creation may cause unexpected results");
            }

            return errors;
        }

        /// <summary>
        /// Validate action parameters without execution
        /// </summary>
        private List<string> ValidateAction(CadAction action)
        {
            List<string> issues = new List<string>();

            if (action.ExecuteDelegate == null)
            {
                issues.Add("No execute delegate defined");
            }

            // Type-specific validation
            switch (action.Type.ToLower())
            {
                case "createplate":
                    ValidatePlateAction(action, issues);
                    break;
                case "addholes":
                    ValidateHoleAction(action, issues);
                    break;
                case "fillet":
                    ValidateFilletAction(action, issues);
                    break;
                case "chamfer":
                    ValidateChamferAction(action, issues);
                    break;
                case "pattern":
                    ValidatePatternAction(action, issues);
                    break;
            }

            return issues;
        }

        private void ValidatePlateAction(CadAction action, List<string> issues)
        {
            double length = action.GetParameter<double>("Length");
            double width = action.GetParameter<double>("Width");
            double height = action.GetParameter<double>("Height");

            if (length <= 0) issues.Add("Length must be positive");
            if (width <= 0) issues.Add("Width must be positive");
            if (height <= 0) issues.Add("Height must be positive");

            if (length > 10000) issues.Add("Length seems very large (>10000mm)");
            if (width > 10000) issues.Add("Width seems very large (>10000mm)");
            if (height > 10000) issues.Add("Height seems very large (>10000mm)");
        }

        private void ValidateHoleAction(CadAction action, List<string> issues)
        {
            double diameter = action.GetParameter<double>("Diameter");
            int count = action.GetParameter<int>("Count");

            if (diameter <= 0) issues.Add("Diameter must be positive");
            if (count <= 0) issues.Add("Hole count must be positive");
            if (count > 100) issues.Add("Hole count seems very high (>100)");
        }

        private void ValidateFilletAction(CadAction action, List<string> issues)
        {
            double radius = action.GetParameter<double>("Radius");

            if (radius <= 0) issues.Add("Radius must be positive");
            if (radius > 100) issues.Add("Radius seems very large (>100mm)");
        }

        private void ValidateChamferAction(CadAction action, List<string> issues)
        {
            double distance = action.GetParameter<double>("Distance");

            if (distance <= 0) issues.Add("Distance must be positive");
            if (distance > 100) issues.Add("Distance seems very large (>100mm)");
        }

        private void ValidatePatternAction(CadAction action, List<string> issues)
        {
            int countX = action.GetParameter<int>("CountX");
            int countY = action.GetParameter<int>("CountY");

            if (countX <= 0) issues.Add("CountX must be positive");
            if (countY <= 0) issues.Add("CountY must be positive");
            if (countX * countY > 1000) issues.Add("Pattern instance count very high (>1000)");
        }

        /// <summary>
        /// Generate execution plan summary
        /// </summary>
        public string GenerateExecutionPlan(List<CadAction> actions)
        {
            StringBuilder plan = new StringBuilder();
            
            plan.AppendLine("EXECUTION PLAN");
            plan.AppendLine("==============");
            plan.AppendLine();
            
            for (int i = 0; i < actions.Count; i++)
            {
                CadAction action = actions[i];
                plan.AppendLine($"{i + 1}. {action.Type}");
                
                if (!string.IsNullOrEmpty(action.Description))
                {
                    plan.AppendLine($"   {action.Description}");
                }
                
                if (action.Parameters != null && action.Parameters.Count > 0)
                {
                    foreach (var param in action.Parameters)
                    {
                        plan.AppendLine($"   {param.Key}: {param.Value}");
                    }
                }
                
                plan.AppendLine();
            }
            
            plan.AppendLine($"Total steps: {actions.Count}");
            
            return plan.ToString();
        }

        private void AddLog(string message)
        {
            _simulationLog.Add(message);
            Logger.Log($"[DRY RUN] {message}");
        }

        /// <summary>
        /// Get simulation log
        /// </summary>
        public List<string> GetSimulationLog()
        {
            return new List<string>(_simulationLog);
        }
    }

    /// <summary>
    /// Dry run result
    /// </summary>
    public class DryRunResult
    {
        public bool Success { get; set; }
        public string WorkflowName { get; set; }
        public int TotalSteps { get; set; }
        public int SimulatedSteps { get; set; }
        public int ValidationWarnings { get; set; }
        public DateTime SimulationTime { get; set; }
        public string ErrorMessage { get; set; }
        public List<string> SimulationLog { get; set; }

        public DryRunResult()
        {
            SimulationLog = new List<string>();
        }

        public override string ToString()
        {
            return $"{WorkflowName}: {SimulatedSteps}/{TotalSteps} steps simulated, {ValidationWarnings} warnings";
        }
    }
}
