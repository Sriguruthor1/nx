using System;
using System.Threading;

namespace NXCadAgent.Application
{
    public class RetryPolicy
    {
        private readonly int _maxRetries;
        private readonly int _initialDelayMs;
        private readonly int _maxDelayMs;
        private readonly double _backoffMultiplier;

        public RetryPolicy(int maxRetries = 3, int initialDelayMs = 100, int maxDelayMs = 5000, double backoffMultiplier = 2.0)
        {
            _maxRetries = maxRetries;
            _initialDelayMs = initialDelayMs;
            _maxDelayMs = maxDelayMs;
            _backoffMultiplier = backoffMultiplier;
        }

        public T Execute<T>(Func<T> operation, Func<Exception, bool> shouldRetry = null)
        {
            int attempt = 0;
            int delay = _initialDelayMs;

            while (true)
            {
                try
                {
                    return operation();
                }
                catch (Exception ex)
                {
                    attempt++;

                    // Check if we should retry
                    bool isTransient = shouldRetry?.Invoke(ex) ?? IsTransientException(ex);
                    
                    if (attempt >= _maxRetries || !isTransient)
                        throw;

                    Console.WriteLine($"Retry attempt {attempt}/{_maxRetries} after {delay}ms. Error: {ex.Message}");
                    Thread.Sleep(delay);

                    // Exponential backoff
                    delay = Math.Min((int)(delay * _backoffMultiplier), _maxDelayMs);
                }
            }
        }

        public void Execute(Action operation, Func<Exception, bool> shouldRetry = null)
        {
            Execute(() =>
            {
                operation();
                return true;
            }, shouldRetry);
        }

        private bool IsTransientException(Exception ex)
        {
            // NX-specific transient errors
            var message = ex.Message?.ToLower() ?? string.Empty;
            
            return message.Contains("timeout") ||
                   message.Contains("busy") ||
                   message.Contains("locked") ||
                   message.Contains("temporary") ||
                   message.Contains("unavailable") ||
                   ex is TimeoutException;
        }
    }
}
