using System;
using System.Threading;
using System.Threading.Tasks;

namespace NXCadAgent.Application
{
    public class ThreadSafeExecutor
    {
        private static readonly object _nxLock = new object();
        private readonly int _defaultTimeoutMs;

        public ThreadSafeExecutor(int defaultTimeoutMs = 30000)
        {
            _defaultTimeoutMs = defaultTimeoutMs;
        }

        public T Execute<T>(Func<T> operation, int? timeoutMs = null)
        {
            if (operation == null)
                throw new ArgumentNullException(nameof(operation));

            int timeout = timeoutMs ?? _defaultTimeoutMs;
            T result = default(T);
            Exception capturedException = null;

            bool acquired = false;
            try
            {
                acquired = Monitor.TryEnter(_nxLock, timeout);
                
                if (!acquired)
                    throw new TimeoutException($"Failed to acquire NX lock within {timeout}ms");

                // Execute with timeout
                var task = Task.Run(() =>
                {
                    try
                    {
                        result = operation();
                    }
                    catch (Exception ex)
                    {
                        capturedException = ex;
                    }
                });

                if (!task.Wait(timeout))
                    throw new TimeoutException($"Operation exceeded timeout of {timeout}ms");

                if (capturedException != null)
                    throw capturedException;

                return result;
            }
            finally
            {
                if (acquired)
                    Monitor.Exit(_nxLock);
            }
        }

        public void Execute(Action operation, int? timeoutMs = null)
        {
            Execute(() =>
            {
                operation();
                return true;
            }, timeoutMs);
        }

        public async Task<T> ExecuteAsync<T>(Func<T> operation, int? timeoutMs = null)
        {
            return await Task.Run(() => Execute(operation, timeoutMs));
        }

        public async Task ExecuteAsync(Action operation, int? timeoutMs = null)
        {
            await Task.Run(() => Execute(operation, timeoutMs));
        }
    }
}
