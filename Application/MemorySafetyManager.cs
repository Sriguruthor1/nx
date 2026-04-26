using System;
using System.Collections.Generic;
using System.Linq;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// STEP 9: Memory Safety Manager
    /// Detects object leaks and cleans unused sketches/features
    /// </summary>
    public class MemorySafetyManager
    {
        private static MemorySafetyManager _instance;
        private static readonly object _lock = new object();

        private HashSet<Tag> _trackedObjects;
        private Dictionary<Tag, DateTime> _objectCreationTime;
        private TimeSpan _unusedObjectThreshold = TimeSpan.FromMinutes(30);
        private int _cleanupCount = 0;

        private MemorySafetyManager()
        {
            _trackedObjects = new HashSet<Tag>();
            _objectCreationTime = new Dictionary<Tag, DateTime>();
        }

        public static MemorySafetyManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new MemorySafetyManager();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // OBJECT TRACKING
        // ============================================================

        /// <summary>
        /// Track NX object for leak detection
        /// </summary>
        public void TrackObject(NXObject obj)
        {
            if (obj == null) return;

            try
            {
                Tag tag = obj.Tag;
                if (!_trackedObjects.Contains(tag))
                {
                    _trackedObjects.Add(tag);
                    _objectCreationTime[tag] = DateTime.Now;
                    Logger.Log($"MemorySafety: Tracking object {obj.GetType().Name} (Tag: {tag})");
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"MemorySafety: Failed to track object - {ex.Message}");
            }
        }

        /// <summary>
        /// Untrack object (when properly deleted)
        /// </summary>
        public void UntrackObject(NXObject obj)
        {
            if (obj == null) return;

            try
            {
                Tag tag = obj.Tag;
                if (_trackedObjects.Contains(tag))
                {
                    _trackedObjects.Remove(tag);
                    _objectCreationTime.Remove(tag);
                    Logger.Log($"MemorySafety: Untracked object (Tag: {tag})");
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"MemorySafety: Failed to untrack object - {ex.Message}");
            }
        }

        // ============================================================
        // LEAK DETECTION
        // ============================================================

        /// <summary>
        /// Detect potential memory leaks
        /// </summary>
        public MemoryLeakReport DetectLeaks()
        {
            Logger.Log("MemorySafety: Running leak detection...");

            MemoryLeakReport report = new MemoryLeakReport
            {
                ScanTime = DateTime.Now,
                TotalTrackedObjects = _trackedObjects.Count
            };

            try
            {
                Session session = NXSession.Instance.GetSession();
                Part workPart = session?.Parts?.Work;

                if (workPart == null)
                {
                    Logger.LogWarning("MemorySafety: No work part available for leak detection");
                    return report;
                }

                // Check for orphaned objects
                List<Tag> orphanedTags = new List<Tag>();
                foreach (Tag tag in _trackedObjects)
                {
                    try
                    {
                        // Try to get object - if it fails, it's orphaned
                        NXObject obj = NXObjectManager.Get(tag);
                        if (obj == null || obj.IsOccurrence)
                        {
                            orphanedTags.Add(tag);
                        }
                    }
                    catch
                    {
                        orphanedTags.Add(tag);
                    }
                }

                // Check for old unused objects
                List<Tag> oldObjectTags = new List<Tag>();
                DateTime threshold = DateTime.Now - _unusedObjectThreshold;
                foreach (var kvp in _objectCreationTime)
                {
                    if (kvp.Value < threshold)
                    {
                        oldObjectTags.Add(kvp.Key);
                    }
                }

                report.OrphanedObjects = orphanedTags.Count;
                report.OldUnusedObjects = oldObjectTags.Count;
                report.PotentialLeaks = orphanedTags.Count + oldObjectTags.Count;

                Logger.Log($"MemorySafety: Leak detection complete - {report.PotentialLeaks} potential leaks found");
            }
            catch (Exception ex)
            {
                Logger.LogError($"MemorySafety: Leak detection failed - {ex.Message}");
                report.ErrorMessage = ex.Message;
            }

            return report;
        }

        // ============================================================
        // CLEANUP
        // ============================================================

        /// <summary>
        /// Clean unused sketches and features
        /// </summary>
        public CleanupReport CleanUnusedObjects()
        {
            Logger.Log("MemorySafety: Starting cleanup of unused objects...");

            CleanupReport report = new CleanupReport
            {
                CleanupTime = DateTime.Now
            };

            try
            {
                Session session = NXSession.Instance.GetSession();
                Part workPart = session?.Parts?.Work;

                if (workPart == null)
                {
                    Logger.LogWarning("MemorySafety: No work part available for cleanup");
                    return report;
                }

                // Clean orphaned tracked objects
                List<Tag> toRemove = new List<Tag>();
                foreach (Tag tag in _trackedObjects)
                {
                    try
                    {
                        NXObject obj = NXObjectManager.Get(tag);
                        if (obj == null || obj.IsOccurrence)
                        {
                            toRemove.Add(tag);
                        }
                    }
                    catch
                    {
                        toRemove.Add(tag);
                    }
                }

                foreach (Tag tag in toRemove)
                {
                    _trackedObjects.Remove(tag);
                    _objectCreationTime.Remove(tag);
                    report.OrphanedObjectsRemoved++;
                }

                // Clean old unused sketches
                report.UnusedSketchesDeleted = CleanUnusedSketches(workPart);

                // Clean old unused features
                report.UnusedFeaturesDeleted = CleanUnusedFeatures(workPart);

                _cleanupCount++;
                report.Success = true;

                Logger.LogSuccess($"MemorySafety: Cleanup complete - Removed {report.TotalCleaned} objects");
            }
            catch (Exception ex)
            {
                Logger.LogError($"MemorySafety: Cleanup failed - {ex.Message}");
                report.Success = false;
                report.ErrorMessage = ex.Message;
            }

            return report;
        }

        private int CleanUnusedSketches(Part workPart)
        {
            int deletedCount = 0;

            try
            {
                List<Sketch> unusedSketches = new List<Sketch>();

                foreach (Sketch sketch in workPart.Sketches)
                {
                    try
                    {
                        // Check if sketch is used by any feature
                        bool isUsed = false;
                        foreach (Feature feature in workPart.Features)
                        {
                            // Check if feature references this sketch
                            if (IsSketchUsedByFeature(sketch, feature))
                            {
                                isUsed = true;
                                break;
                            }
                        }

                        if (!isUsed)
                        {
                            unusedSketches.Add(sketch);
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.LogWarning($"MemorySafety: Error checking sketch - {ex.Message}");
                    }
                }

                // Delete unused sketches
                if (unusedSketches.Count > 0)
                {
                    Session session = NXSession.Instance.GetSession();
                    NXObject[] objectsToDelete = unusedSketches.Cast<NXObject>().ToArray();
                    
                    session.UpdateManager.AddObjectsToDeleteList(objectsToDelete);
                    session.UpdateManager.DoUpdate(session.UpdateManager.NewestVisibleMark);
                    
                    deletedCount = unusedSketches.Count;
                    Logger.Log($"MemorySafety: Deleted {deletedCount} unused sketches");
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"MemorySafety: Failed to clean sketches - {ex.Message}");
            }

            return deletedCount;
        }

        private int CleanUnusedFeatures(Part workPart)
        {
            int deletedCount = 0;

            try
            {
                // Note: Be very careful with feature deletion
                // Only delete features that are explicitly marked as temporary or test features
                // For production, this should be conservative

                Logger.Log("MemorySafety: Feature cleanup skipped (conservative mode)");
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"MemorySafety: Failed to clean features - {ex.Message}");
            }

            return deletedCount;
        }

        private bool IsSketchUsedByFeature(Sketch sketch, Feature feature)
        {
            try
            {
                // Check if feature has sketch as parent
                foreach (NXObject parent in feature.GetParents())
                {
                    if (parent is Sketch && parent.Tag == sketch.Tag)
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // If we can't determine, assume it's used (conservative)
                return true;
            }

            return false;
        }

        // ============================================================
        // MEMORY STATISTICS
        // ============================================================

        /// <summary>
        /// Get memory usage statistics
        /// </summary>
        public MemoryStats GetMemoryStats()
        {
            MemoryStats stats = new MemoryStats
            {
                TrackedObjectCount = _trackedObjects.Count,
                CleanupRunCount = _cleanupCount,
                ProcessMemoryMB = GC.GetTotalMemory(false) / (1024.0 * 1024.0)
            };

            try
            {
                Session session = NXSession.Instance.GetSession();
                Part workPart = session?.Parts?.Work;

                if (workPart != null)
                {
                    stats.SketchCount = workPart.Sketches.ToArray().Length;
                    stats.FeatureCount = workPart.Features.ToArray().Length;
                    stats.BodyCount = workPart.Bodies.ToArray().Length;
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"MemorySafety: Failed to get memory stats - {ex.Message}");
            }

            return stats;
        }

        /// <summary>
        /// Force garbage collection
        /// </summary>
        public void ForceGarbageCollection()
        {
            Logger.Log("MemorySafety: Forcing garbage collection...");
            
            long beforeMB = GC.GetTotalMemory(false) / (1024 * 1024);
            
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            
            long afterMB = GC.GetTotalMemory(false) / (1024 * 1024);
            long freedMB = beforeMB - afterMB;
            
            Logger.Log($"MemorySafety: GC complete - Freed {freedMB}MB (Before: {beforeMB}MB, After: {afterMB}MB)");
        }

        // ============================================================
        // CONFIGURATION
        // ============================================================

        /// <summary>
        /// Set threshold for unused object cleanup
        /// </summary>
        public void SetUnusedObjectThreshold(TimeSpan threshold)
        {
            _unusedObjectThreshold = threshold;
            Logger.Log($"MemorySafety: Unused object threshold set to {threshold.TotalMinutes} minutes");
        }

        /// <summary>
        /// Clear all tracking data
        /// </summary>
        public void ClearTracking()
        {
            _trackedObjects.Clear();
            _objectCreationTime.Clear();
            Logger.Log("MemorySafety: All tracking data cleared");
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public class MemoryLeakReport
    {
        public DateTime ScanTime { get; set; }
        public int TotalTrackedObjects { get; set; }
        public int OrphanedObjects { get; set; }
        public int OldUnusedObjects { get; set; }
        public int PotentialLeaks { get; set; }
        public string ErrorMessage { get; set; }

        public override string ToString()
        {
            return $"Leak Report: {PotentialLeaks} potential leaks ({OrphanedObjects} orphaned, {OldUnusedObjects} old unused)";
        }
    }

    public class CleanupReport
    {
        public DateTime CleanupTime { get; set; }
        public bool Success { get; set; }
        public int OrphanedObjectsRemoved { get; set; }
        public int UnusedSketchesDeleted { get; set; }
        public int UnusedFeaturesDeleted { get; set; }
        public string ErrorMessage { get; set; }

        public int TotalCleaned => OrphanedObjectsRemoved + UnusedSketchesDeleted + UnusedFeaturesDeleted;

        public override string ToString()
        {
            return $"Cleanup: {TotalCleaned} objects removed ({OrphanedObjectsRemoved} orphaned, {UnusedSketchesDeleted} sketches, {UnusedFeaturesDeleted} features)";
        }
    }

    public class MemoryStats
    {
        public int TrackedObjectCount { get; set; }
        public int CleanupRunCount { get; set; }
        public double ProcessMemoryMB { get; set; }
        public int SketchCount { get; set; }
        public int FeatureCount { get; set; }
        public int BodyCount { get; set; }

        public override string ToString()
        {
            return $"Memory: {ProcessMemoryMB:F2}MB, Tracked: {TrackedObjectCount}, Sketches: {SketchCount}, Features: {FeatureCount}, Bodies: {BodyCount}";
        }
    }
}
