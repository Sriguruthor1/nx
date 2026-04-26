using System;
using NXOpen;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// Application: NX Session Validator
    /// Validates NX session state before operations
    /// Ensures session exists and part is loaded
    /// </summary>
    public class NXSessionValidator
    {
        private Session _session;
        private Part _workPart;
        private string _errorMessage;

        public NXSessionValidator()
        {
            _errorMessage = string.Empty;
        }

        // ============================================================
        // SESSION VALIDATION
        // ============================================================

        /// <summary>
        /// Validate NX session exists and is valid
        /// </summary>
        public bool ValidateSession()
        {
            try
            {
                _session = Session.GetSession();

                if (_session == null)
                {
                    _errorMessage = "NX session not found. Please ensure NX is running.";
                    Logger.LogError(_errorMessage);
                    return false;
                }

                Logger.Log("NX session validated");
                return true;
            }
            catch (Exception ex)
            {
                _errorMessage = string.Format("Failed to get NX session: {0}", ex.Message);
                Logger.LogError(_errorMessage);
                return false;
            }
        }

        // ============================================================
        // PART VALIDATION
        // ============================================================

        /// <summary>
        /// Validate work part is loaded
        /// </summary>
        public bool ValidateWorkPart()
        {
            try
            {
                if (_session == null)
                {
                    if (!ValidateSession())
                    {
                        return false;
                    }
                }

                _workPart = _session.Parts.Work;

                if (_workPart == null)
                {
                    _errorMessage = "No work part loaded. Please open or create a part file.";
                    Logger.LogError(_errorMessage);
                    return false;
                }

                Logger.Log(string.Format("Work part validated: {0}", _workPart.Name));
                return true;
            }
            catch (Exception ex)
            {
                _errorMessage = string.Format("Failed to get work part: {0}", ex.Message);
                Logger.LogError(_errorMessage);
                return false;
            }
        }

        // ============================================================
        // DISPLAY PART VALIDATION
        // ============================================================

        /// <summary>
        /// Validate display part exists
        /// </summary>
        public bool ValidateDisplayPart()
        {
            try
            {
                if (_session == null)
                {
                    if (!ValidateSession())
                    {
                        return false;
                    }
                }

                Part displayPart = _session.Parts.Display;

                if (displayPart == null)
                {
                    _errorMessage = "No display part found.";
                    Logger.LogWarning(_errorMessage);
                    return false;
                }

                Logger.Log(string.Format("Display part validated: {0}", displayPart.Name));
                return true;
            }
            catch (Exception ex)
            {
                _errorMessage = string.Format("Failed to get display part: {0}", ex.Message);
                Logger.LogError(_errorMessage);
                return false;
            }
        }

        // ============================================================
        // COMPLETE VALIDATION
        // ============================================================

        /// <summary>
        /// Validate complete NX environment (session + work part)
        /// </summary>
        public bool ValidateEnvironment()
        {
            Logger.Log("Validating NX environment...");

            // Step 1: Validate session
            if (!ValidateSession())
            {
                return false;
            }

            // Step 2: Validate work part
            if (!ValidateWorkPart())
            {
                return false;
            }

            Logger.LogSuccess("NX environment validated successfully");
            return true;
        }

        // ============================================================
        // PART STATE VALIDATION
        // ============================================================

        /// <summary>
        /// Validate part is in modifiable state
        /// </summary>
        public bool ValidatePartModifiable()
        {
            try
            {
                if (!ValidateWorkPart())
                {
                    return false;
                }

                if (_workPart.IsReadOnly)
                {
                    _errorMessage = string.Format("Part '{0}' is read-only and cannot be modified.", _workPart.Name);
                    Logger.LogError(_errorMessage);
                    return false;
                }

                Logger.Log("Part is modifiable");
                return true;
            }
            catch (Exception ex)
            {
                _errorMessage = string.Format("Failed to check part state: {0}", ex.Message);
                Logger.LogError(_errorMessage);
                return false;
            }
        }

        /// <summary>
        /// Validate part is fully loaded
        /// </summary>
        public bool ValidatePartFullyLoaded()
        {
            try
            {
                if (!ValidateWorkPart())
                {
                    return false;
                }

                PartLoadStatus loadStatus = _workPart.PartLoadStatus;

                if (loadStatus != PartLoadStatus.FullyLoaded)
                {
                    _errorMessage = string.Format("Part '{0}' is not fully loaded (status: {1})", _workPart.Name, loadStatus);
                    Logger.LogWarning(_errorMessage);
                    return false;
                }

                Logger.Log("Part is fully loaded");
                return true;
            }
            catch (Exception ex)
            {
                _errorMessage = string.Format("Failed to check part load status: {0}", ex.Message);
                Logger.LogError(_errorMessage);
                return false;
            }
        }

        // ============================================================
        // UNITS VALIDATION
        // ============================================================

        /// <summary>
        /// Validate part units (warn if not millimeters)
        /// </summary>
        public bool ValidatePartUnits()
        {
            try
            {
                if (!ValidateWorkPart())
                {
                    return false;
                }

                BasePart.Units units = _workPart.PartUnits;

                if (units != BasePart.Units.Millimeters)
                {
                    Logger.LogWarning(string.Format("Part units are {0}, not Millimeters. Dimensions may need adjustment.", units));
                }
                else
                {
                    Logger.Log("Part units: Millimeters");
                }

                return true;
            }
            catch (Exception ex)
            {
                _errorMessage = string.Format("Failed to check part units: {0}", ex.Message);
                Logger.LogError(_errorMessage);
                return false;
            }
        }

        // ============================================================
        // ERROR REPORTING
        // ============================================================

        public string GetErrorMessage()
        {
            return _errorMessage;
        }

        public bool HasError()
        {
            return !string.IsNullOrEmpty(_errorMessage);
        }

        public void ClearError()
        {
            _errorMessage = string.Empty;
        }

        // ============================================================
        // PROPERTIES
        // ============================================================

        public Session Session => _session;
        public Part WorkPart => _workPart;
    }
}
