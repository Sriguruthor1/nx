using System;
using System.Collections.Generic;
using System.Linq;
using NXOpen;
using NXOpen.Features;

namespace NXCadAgent.Core
{
    public class GeometryValidator
    {
        private readonly Session _session;

        public GeometryValidator()
        {
            _session = Session.GetSession();
        }

        public ValidationResult ValidateDependencies(Feature feature)
        {
            try
            {
                var parents = feature.GetParents();
                var invalidParents = new List<string>();

                foreach (var parent in parents)
                {
                    if (parent is Feature parentFeature)
                    {
                        if (parentFeature.Suppressed)
                        {
                            invalidParents.Add($"Parent feature '{parentFeature.Name}' is suppressed");
                        }
                    }
                }

                if (invalidParents.Any())
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = $"Invalid dependencies: {string.Join(", ", invalidParents)}"
                    };
                }

                return new ValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Dependency validation failed: {ex.Message}"
                };
            }
        }

        public ValidationResult ValidateBodyForOperation(Body body, string operationType)
        {
            try
            {
                if (body == null)
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Body is null"
                    };
                }

                if (body.IsBlanked)
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Body is blanked"
                    };
                }

                // Validate based on operation type
                switch (operationType.ToLower())
                {
                    case "hole":
                    case "fillet":
                    case "chamfer":
                        if (body.GetFaces().Length == 0)
                        {
                            return new ValidationResult
                            {
                                IsValid = false,
                                ErrorMessage = $"Body has no faces for {operationType} operation"
                            };
                        }
                        break;

                    case "pattern":
                        if (body.GetFaces().Length == 0 && body.GetEdges().Length == 0)
                        {
                            return new ValidationResult
                            {
                                IsValid = false,
                                ErrorMessage = "Body has no geometry for pattern operation"
                            };
                        }
                        break;
                }

                return new ValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Body validation failed: {ex.Message}"
                };
            }
        }

        public ValidationResult ValidateSketchForExtrusion(Sketch sketch)
        {
            try
            {
                if (sketch == null)
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Sketch is null"
                    };
                }

                var curves = sketch.GetAllGeometry();
                if (curves.Length == 0)
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Sketch has no geometry"
                    };
                }

                return new ValidationResult { IsValid = true };
            }
            catch (Exception ex)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Sketch validation failed: {ex.Message}"
                };
            }
        }

        public bool HasValidWorkPart()
        {
            return _session?.Parts?.Work != null;
        }
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
    }
}
