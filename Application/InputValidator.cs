using System;
using System.Collections.Generic;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// Application: Input Validator
    /// Validates all input parameters before CAD operations
    /// Prevents negative/zero values and invalid inputs
    /// </summary>
    public class InputValidator
    {
        private readonly List<string> _validationErrors;

        public InputValidator()
        {
            _validationErrors = new List<string>();
        }

        // ============================================================
        // DIMENSION VALIDATION
        // ============================================================

        /// <summary>
        /// Validate positive dimension (length, width, height, diameter, etc.)
        /// </summary>
        public bool ValidateDimension(string parameterName, double value, double minValue = 0.1, double maxValue = 10000)
        {
            _validationErrors.Clear();

            // Check for NaN or Infinity
            if (double.IsNaN(value))
            {
                _validationErrors.Add(string.Format("{0} is not a valid number (NaN)", parameterName));
                return false;
            }

            if (double.IsInfinity(value))
            {
                _validationErrors.Add(string.Format("{0} is not a valid number (Infinity)", parameterName));
                return false;
            }

            // Check for negative or zero
            if (value <= 0)
            {
                _validationErrors.Add(string.Format("{0} must be positive (got {1})", parameterName, value));
                return false;
            }

            // Check minimum value
            if (value < minValue)
            {
                _validationErrors.Add(string.Format("{0} must be at least {1}mm (got {2})", parameterName, minValue, value));
                return false;
            }

            // Check maximum value
            if (value > maxValue)
            {
                _validationErrors.Add(string.Format("{0} must be at most {1}mm (got {2})", parameterName, maxValue, value));
                return false;
            }

            return true;
        }

        /// <summary>
        /// Validate multiple dimensions at once
        /// </summary>
        public bool ValidateDimensions(Dictionary<string, double> dimensions, double minValue = 0.1, double maxValue = 10000)
        {
            _validationErrors.Clear();
            bool allValid = true;

            foreach (var kvp in dimensions)
            {
                if (!ValidateDimension(kvp.Key, kvp.Value, minValue, maxValue))
                {
                    allValid = false;
                }
            }

            return allValid;
        }

        // ============================================================
        // COUNT VALIDATION
        // ============================================================

        /// <summary>
        /// Validate positive integer count (hole count, pattern count, etc.)
        /// </summary>
        public bool ValidateCount(string parameterName, int value, int minValue = 1, int maxValue = 100)
        {
            _validationErrors.Clear();

            if (value < minValue)
            {
                _validationErrors.Add(string.Format("{0} must be at least {1} (got {2})", parameterName, minValue, value));
                return false;
            }

            if (value > maxValue)
            {
                _validationErrors.Add(string.Format("{0} must be at most {1} (got {2})", parameterName, maxValue, value));
                return false;
            }

            return true;
        }

        // ============================================================
        // POSITION VALIDATION
        // ============================================================

        /// <summary>
        /// Validate 3D position coordinates
        /// </summary>
        public bool ValidatePosition(double x, double y, double z, double minCoord = -10000, double maxCoord = 10000)
        {
            _validationErrors.Clear();
            bool valid = true;

            if (double.IsNaN(x) || double.IsInfinity(x))
            {
                _validationErrors.Add(string.Format("X coordinate is invalid: {0}", x));
                valid = false;
            }
            else if (x < minCoord || x > maxCoord)
            {
                _validationErrors.Add(string.Format("X coordinate out of range: {0} (must be between {1} and {2})", x, minCoord, maxCoord));
                valid = false;
            }

            if (double.IsNaN(y) || double.IsInfinity(y))
            {
                _validationErrors.Add(string.Format("Y coordinate is invalid: {0}", y));
                valid = false;
            }
            else if (y < minCoord || y > maxCoord)
            {
                _validationErrors.Add(string.Format("Y coordinate out of range: {0} (must be between {1} and {2})", y, minCoord, maxCoord));
                valid = false;
            }

            if (double.IsNaN(z) || double.IsInfinity(z))
            {
                _validationErrors.Add(string.Format("Z coordinate is invalid: {0}", z));
                valid = false;
            }
            else if (z < minCoord || z > maxCoord)
            {
                _validationErrors.Add(string.Format("Z coordinate out of range: {0} (must be between {1} and {2})", z, minCoord, maxCoord));
                valid = false;
            }

            return valid;
        }

        // ============================================================
        // STRING VALIDATION
        // ============================================================

        /// <summary>
        /// Validate non-empty string
        /// </summary>
        public bool ValidateString(string parameterName, string value, int minLength = 1, int maxLength = 255)
        {
            _validationErrors.Clear();

            if (value == null)
            {
                _validationErrors.Add(string.Format("{0} cannot be null", parameterName));
                return false;
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                _validationErrors.Add(string.Format("{0} cannot be empty", parameterName));
                return false;
            }

            if (value.Length < minLength)
            {
                _validationErrors.Add(string.Format("{0} must be at least {1} characters (got {2})", parameterName, minLength, value.Length));
                return false;
            }

            if (value.Length > maxLength)
            {
                _validationErrors.Add(string.Format("{0} must be at most {1} characters (got {2})", parameterName, maxLength, value.Length));
                return false;
            }

            return true;
        }

        // ============================================================
        // OBJECT VALIDATION
        // ============================================================

        /// <summary>
        /// Validate object is not null
        /// </summary>
        public bool ValidateNotNull(string parameterName, object value)
        {
            _validationErrors.Clear();

            if (value == null)
            {
                _validationErrors.Add(string.Format("{0} cannot be null", parameterName));
                return false;
            }

            return true;
        }

        // ============================================================
        // ERROR REPORTING
        // ============================================================

        public List<string> GetErrors()
        {
            return new List<string>(_validationErrors);
        }

        public string GetErrorMessage()
        {
            if (_validationErrors.Count == 0)
            {
                return string.Empty;
            }

            if (_validationErrors.Count == 1)
            {
                return _validationErrors[0];
            }

            return string.Format("Validation failed with {0} errors: {1}", 
                _validationErrors.Count, 
                string.Join("; ", _validationErrors));
        }

        public bool HasErrors()
        {
            return _validationErrors.Count > 0;
        }

        public void ClearErrors()
        {
            _validationErrors.Clear();
        }
    }
}
