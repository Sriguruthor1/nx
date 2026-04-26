using System;
using System.Threading;

namespace NXCadAgent.Core
{
    public class ContextLock
    {
        private static readonly object _globalLock = new object();
        private static int _lockCount = 0;
        private static string _currentOperation = null;

        public static IDisposable Acquire(string operationName, int timeoutMs = 30000)
        {
            var acquired = Monitor.TryEnter(_globalLock, timeoutMs);
            
            if (!acquired)
            {
                var msg = $"Failed to acquire context lock for '{operationName}'. Current operation: '{_currentOperation}'";
                StructuredLogger.LogError(msg, new TimeoutException(msg));
                throw new TimeoutException(msg);
            }

            _lockCount++;
            _currentOperation = operationName;
            
            StructuredLogger.Log("Context lock acquired", new 
            { 
                Operation = operationName, 
                LockCount = _lockCount 
            });

            return new LockScope(operationName);
        }

        private class LockScope : IDisposable
        {
            private readonly string _operation;
            private bool _disposed;

            public LockScope(string operation)
            {
                _operation = operation;
            }

            public void Dispose()
            {
                if (_disposed) return;

                _lockCount--;
                _currentOperation = null;
                Monitor.Exit(_globalLock);
                
                StructuredLogger.Log("Context lock released", new 
                { 
                    Operation = _operation, 
                    LockCount = _lockCount 
                });

                _disposed = true;
            }
        }

        public static bool IsLocked => Monitor.IsEntered(_globalLock);
        public static string CurrentOperation => _currentOperation;
    }
}
