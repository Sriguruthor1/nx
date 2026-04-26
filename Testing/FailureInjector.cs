using System;
using System.Collections.Generic;

namespace NXCadAgent.Testing
{
    public class FailureInjector
    {
        private readonly Random _random = new Random();
        private readonly Dictionary<FailureType, double> _failureRates = new Dictionary<FailureType, double>();
        private int _injectionCount = 0;

        public bool IsEnabled { get; set; }

        public void SetFailureRate(FailureType type, double rate)
        {
            if (rate < 0 || rate > 1)
                throw new ArgumentException("Rate must be between 0 and 1");
            
            _failureRates[type] = rate;
        }

        public void InjectIfNeeded(FailureType type)
        {
            if (!IsEnabled) return;
            
            if (!_failureRates.ContainsKey(type))
                return;

            if (_random.NextDouble() < _failureRates[type])
            {
                _injectionCount++;
                throw CreateException(type);
            }
        }

        public int GetInjectionCount() => _injectionCount;

        public void Reset()
        {
            _injectionCount = 0;
        }

        private Exception CreateException(FailureType type)
        {
            switch (type)
            {
                case FailureType.Timeout:
                    return new TimeoutException("Injected timeout failure");
                
                case FailureType.NullReference:
                    return new NullReferenceException("Injected null reference failure");
                
                case FailureType.InvalidOperation:
                    return new InvalidOperationException("Injected invalid operation failure");
                
                case FailureType.OutOfMemory:
                    return new OutOfMemoryException("Injected out of memory failure");
                
                case FailureType.ArgumentException:
                    return new ArgumentException("Injected argument exception failure");
                
                case FailureType.UnauthorizedAccess:
                    return new UnauthorizedAccessException("Injected unauthorized access failure");
                
                default:
                    return new Exception("Injected generic failure");
            }
        }
    }

    public enum FailureType
    {
        Timeout,
        NullReference,
        InvalidOperation,
        OutOfMemory,
        ArgumentException,
        UnauthorizedAccess
    }
}
