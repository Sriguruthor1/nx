using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Application
{
    public class TransactionManager
    {
        private readonly Session _session;
        private readonly UFSession _ufSession;
        private readonly Stack<Action> _rollbackActions;
        private readonly List<NXObject> _createdObjects;
        private bool _inTransaction;

        public TransactionManager(Session session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _ufSession = UFSession.GetUFSession();
            _rollbackActions = new Stack<Action>();
            _createdObjects = new List<NXObject>();
            _inTransaction = false;
        }

        public void BeginTransaction()
        {
            if (_inTransaction)
                throw new InvalidOperationException("Transaction already in progress");

            _rollbackActions.Clear();
            _createdObjects.Clear();
            _inTransaction = true;
        }

        public void Commit()
        {
            if (!_inTransaction)
                throw new InvalidOperationException("No transaction in progress");

            _rollbackActions.Clear();
            _createdObjects.Clear();
            _inTransaction = false;
        }

        public void Rollback()
        {
            if (!_inTransaction)
                return;

            try
            {
                // Execute rollback actions in reverse order
                while (_rollbackActions.Count > 0)
                {
                    var action = _rollbackActions.Pop();
                    try
                    {
                        action?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        // Log but continue rolling back
                        Console.WriteLine($"Rollback action failed: {ex.Message}");
                    }
                }

                // Delete created objects
                foreach (var obj in _createdObjects)
                {
                    try
                    {
                        if (obj != null && !obj.IsOccurrence)
                        {
                            var update = _session.UpdateManager.CreateUpdateObject();
                            update.AddObjectToDelete(obj);
                            update.DoUpdate();
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Failed to delete object during rollback: {ex.Message}");
                    }
                }
            }
            finally
            {
                _rollbackActions.Clear();
                _createdObjects.Clear();
                _inTransaction = false;
            }
        }

        public void RegisterCreatedObject(NXObject obj)
        {
            if (_inTransaction && obj != null)
                _createdObjects.Add(obj);
        }

        public void RegisterRollbackAction(Action action)
        {
            if (_inTransaction && action != null)
                _rollbackActions.Push(action);
        }

        public bool IsInTransaction => _inTransaction;
    }
}
