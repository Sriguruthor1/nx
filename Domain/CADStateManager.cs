using System;
using NXOpen;

namespace NXCadAgent.Domain
{
    /// <summary>
    /// Domain: CAD State Manager
    /// Manages the current state of CAD operations
    /// NO NXOpen API calls - only state management
    /// </summary>
    public class CADStateManager
    {
        private static CADStateManager _instance;
        private static readonly object _lock = new object();

        // State tracking
        private bool _hasActiveSketch;
        private bool _hasActiveBody;
        private string _currentSketchName;
        private string _currentBodyName;
        private int _featureCount;
        private int _sketchCount;

        private CADStateManager()
        {
            _hasActiveSketch = false;
            _hasActiveBody = false;
            _featureCount = 0;
            _sketchCount = 0;
        }

        public static CADStateManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new CADStateManager();
                        }
                    }
                }
                return _instance;
            }
        }

        // State properties
        public bool HasActiveSketch => _hasActiveSketch;
        public bool HasActiveBody => _hasActiveBody;
        public string CurrentSketchName => _currentSketchName;
        public string CurrentBodyName => _currentBodyName;
        public int FeatureCount => _featureCount;
        public int SketchCount => _sketchCount;

        // State management methods
        public void SetActiveSketch(string sketchName)
        {
            _hasActiveSketch = true;
            _currentSketchName = sketchName;
            _sketchCount++;
        }

        public void ClearActiveSketch()
        {
            _hasActiveSketch = false;
            _currentSketchName = null;
        }

        public void SetActiveBody(string bodyName)
        {
            _hasActiveBody = true;
            _currentBodyName = bodyName;
        }

        public void ClearActiveBody()
        {
            _hasActiveBody = false;
            _currentBodyName = null;
        }

        public void IncrementFeatureCount()
        {
            _featureCount++;
        }

        public void Reset()
        {
            _hasActiveSketch = false;
            _hasActiveBody = false;
            _currentSketchName = null;
            _currentBodyName = null;
            _featureCount = 0;
            _sketchCount = 0;
        }

        public string GetStateReport()
        {
            return string.Format(
                "State: Sketch={0}, Body={1}, Features={2}, Sketches={3}",
                _hasActiveSketch ? "Active" : "None",
                _hasActiveBody ? "Active" : "None",
                _featureCount,
                _sketchCount
            );
        }
    }
}
