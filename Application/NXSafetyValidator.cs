using System;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Application
{
    public class NXSafetyValidator
    {
        private readonly Session _session;
        private readonly UFSession _ufSession;

        public NXSafetyValidator(Session session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _ufSession = UFSession.GetUFSession();
        }

        public ValidationResult ValidateSession()
        {
            try
            {
                if (_session == null)
                    return ValidationResult.Fail("Session is null");

                if (_session.Parts == null)
                    return ValidationResult.Fail("Parts collection is null");

                return ValidationResult.Success();
            }
            catch (Exception ex)
            {
                return ValidationResult.Fail($"Session validation failed: {ex.Message}");
            }
        }

        public ValidationResult ValidateWorkPart()
        {
            try
            {
                var sessionResult = ValidateSession();
                if (!sessionResult.IsValid)
                    return sessionResult;

                var workPart = _session.Parts.Work;
                if (workPart == null)
                    return ValidationResult.Fail("No work part is active");

                if (workPart.IsFullyLoaded == false)
                    return ValidationResult.Fail("Work part is not fully loaded");

                return ValidationResult.Success();
            }
            catch (Exception ex)
            {
                return ValidationResult.Fail($"Work part validation failed: {ex.Message}");
            }
        }

        public ValidationResult ValidateObject(NXObject obj, string objectType = "Object")
        {
            try
            {
                if (obj == null)
                    return ValidationResult.Fail($"{objectType} is null");

                if (obj.IsOccurrence)
                    return ValidationResult.Fail($"{objectType} is an occurrence and cannot be modified");

                if (obj.Prototype != null)
                    return ValidationResult.Fail($"{objectType} is a prototype");

                return ValidationResult.Success();
            }
            catch (Exception ex)
            {
                return ValidationResult.Fail($"{objectType} validation failed: {ex.Message}");
            }
        }

        public ValidationResult ValidateDimensions(double value, string dimensionName, double min = 0.001, double max = 10000)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return ValidationResult.Fail($"{dimensionName} is not a valid number");

            if (value < min)
                return ValidationResult.Fail($"{dimensionName} ({value}) is below minimum ({min})");

            if (value > max)
                return ValidationResult.Fail($"{dimensionName} ({value}) exceeds maximum ({max})");

            return ValidationResult.Success();
        }

        public ValidationResult ValidateSketch(Sketch sketch)
        {
            var objResult = ValidateObject(sketch, "Sketch");
            if (!objResult.IsValid)
                return objResult;

            try
            {
                if (sketch.GetAllGeometry().Length == 0)
                    return ValidationResult.Fail("Sketch has no geometry");

                return ValidationResult.Success();
            }
            catch (Exception ex)
            {
                return ValidationResult.Fail($"Sketch validation failed: {ex.Message}");
            }
        }

        public ValidationResult ValidateBody(Body body)
        {
            var objResult = ValidateObject(body, "Body");
            if (!objResult.IsValid)
                return objResult;

            try
            {
                if (body.IsSolidBody == false && body.IsSheetBody == false)
                    return ValidationResult.Fail("Body is neither solid nor sheet");

                return ValidationResult.Success();
            }
            catch (Exception ex)
            {
                return ValidationResult.Fail($"Body validation failed: {ex.Message}");
            }
        }
    }

    public class ValidationResult
    {
        public bool IsValid { get; private set; }
        public string Message { get; private set; }

        private ValidationResult(bool isValid, string message)
        {
            IsValid = isValid;
            Message = message ?? string.Empty;
        }

        public static ValidationResult Success() => new ValidationResult(true, string.Empty);
        public static ValidationResult Fail(string message) => new ValidationResult(false, message);
    }
}
