using System;
using NXOpen;
using NXOpen.UF;

namespace NXCadAgent.Core
{
    /// <summary>
    /// Manages NX Session - Singleton pattern
    /// </summary>
    public class NXSession
    {
        private static NXSession _instance;
        private Session _session;
        private UFSession _ufSession;

        private NXSession()
        {
            // Private constructor for singleton
        }

        public static NXSession Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new NXSession();
                }
                return _instance;
            }
        }

        /// <summary>
        /// Get or connect to NX session
        /// </summary>
        public Session GetSession()
        {
            try
            {
                if (_session == null)
                {
                    _session = Session.GetSession();
                }
                return _session;
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to get NX Session. Make sure NX is running. Error: " + ex.Message);
            }
        }

        /// <summary>
        /// Get UF Session for legacy NX Open functions
        /// </summary>
        public UFSession GetUFSession()
        {
            try
            {
                if (_ufSession == null)
                {
                    _ufSession = UFSession.GetUFSession();
                }
                return _ufSession;
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to get UF Session. Error: " + ex.Message);
            }
        }

        /// <summary>
        /// Check if NX session is active
        /// </summary>
        public bool IsSessionActive()
        {
            try
            {
                _session = Session.GetSession();
                return _session != null;
            }
            catch
            {
                return false;
            }
        }
    }
}
