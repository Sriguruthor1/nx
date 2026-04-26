using System;
using System.Collections.Generic;
using NXOpen;

namespace NXCadAgent.Core
{
    public class PerformanceOptimizer
    {
        private readonly Session _session;
        private bool _updatesSuppressed;
        private int _operationCount;
        private readonly List<Action> _deferredOperations = new List<Action>();

        public PerformanceOptimizer()
        {
            _session = Session.GetSession();
        }

        public IDisposable SuppressUpdates()
        {
            return new UpdateSuppressionScope(this);
        }

        private void BeginSuppression()
        {
            if (_updatesSuppressed) return;

            try
            {
                var workPart = _session.Parts.Work;
                if (workPart != null)
                {
                    workPart.ModelingViews.WorkView.SuppressDisplay();
                    _updatesSuppressed = true;
                    StructuredLogger.Log("Display updates suppressed");
                }
            }
            catch (Exception ex)
            {
                StructuredLogger.LogWarning("Failed to suppress updates", new { Error = ex.Message });
            }
        }

        private void EndSuppression()
        {
            if (!_updatesSuppressed) return;

            try
            {
                var workPart = _session.Parts.Work;
                if (workPart != null)
                {
                    workPart.ModelingViews.WorkView.ResumeDisplay();
                    _updatesSuppressed = false;
                    StructuredLogger.Log("Display updates resumed", new { OperationCount = _operationCount });
                }
            }
            catch (Exception ex)
            {
                StructuredLogger.LogWarning("Failed to resume updates", new { Error = ex.Message });
            }

            _operationCount = 0;
        }

        public void IncrementOperationCount()
        {
            _operationCount++;
        }

        public void DeferOperation(Action operation)
        {
            _deferredOperations.Add(operation);
        }

        public void ExecuteDeferredOperations()
        {
            if (_deferredOperations.Count == 0) return;

            StructuredLogger.Log("Executing deferred operations", new { Count = _deferredOperations.Count });

            using (SuppressUpdates())
            {
                foreach (var operation in _deferredOperations)
                {
                    try
                    {
                        operation();
                    }
                    catch (Exception ex)
                    {
                        StructuredLogger.LogError("Deferred operation failed", ex);
                    }
                }
            }

            _deferredOperations.Clear();
        }

        public void OptimizeRefresh()
        {
            try
            {
                var workPart = _session.Parts.Work;
                if (workPart != null)
                {
                    // Only refresh if needed
                    if (_operationCount > 0)
                    {
                        workPart.ModelingViews.WorkView.Fit();
                        StructuredLogger.Log("View refreshed", new { OperationCount = _operationCount });
                    }
                }
            }
            catch (Exception ex)
            {
                StructuredLogger.LogWarning("Refresh optimization failed", new { Error = ex.Message });
            }
        }

        private class UpdateSuppressionScope : IDisposable
        {
            private readonly PerformanceOptimizer _optimizer;
            private bool _disposed;

            public UpdateSuppressionScope(PerformanceOptimizer optimizer)
            {
                _optimizer = optimizer;
                _optimizer.BeginSuppression();
            }

            public void Dispose()
            {
                if (_disposed) return;
                _optimizer.EndSuppression();
                _disposed = true;
            }
        }
    }
}
