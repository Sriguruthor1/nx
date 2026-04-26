using System;
using System.Collections.Generic;
using System.Linq;
using NXOpen;
using NXOpen.Features;
using NXCadAgent.Core;
using NXCadAgent.Infrastructure;

namespace NXCadAgent.Application
{
    /// <summary>
    /// ENTERPRISE: Safe Delete Manager
    /// Dependency-aware deletion with reverse order deletion
    /// Prevents orphaned references and corrupted state
    /// </summary>
    public class SafeDeleteManager
    {
        private static SafeDeleteManager _instance;
        private static readonly object _lock = new object();

        private Dictionary<Tag, List<Tag>> _dependencyGraph;
        private HashSet<Tag> _deletedObjects;
        private NXThreadSafetyManager _threadSafety;

        private SafeDeleteManager()
        {
            _dependencyGraph = new Dictionary<Tag, List<Tag>>();
            _deletedObjects = new HashSet<Tag>();
            _threadSafety = NXThreadSafetyManager.Instance;
        }

        public static SafeDeleteManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new SafeDeleteManager();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // DEPENDENCY TRACKING
        // ============================================================

        /// <summary>
        /// Track dependency: dependent depends on dependency
        /// Example: Feature depends on Sketch
        /// </summary>
        public void TrackDependency(NXObject dependent, NXObject dependency)
        {
            if (dependent == null || dependency == null)
                return;

            try
            {
                Tag dependentTag = dependent.Tag;
                Tag dependencyTag = dependency.Tag;

                if (!_dependencyGraph.ContainsKey(dependentTag))
                {
                    _dependencyGraph[dependentTag] = new List<Tag>();
                }

                if (!_dependencyGraph[dependentTag].Contains(dependencyTag))
                {
                    _dependencyGraph[dependentTag].Add(dependencyTag);
                    Logger.Log($"SafeDelete: Tracked dependency - {dependent.GetType().Name} depends on {dependency.GetType().Name}");
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"SafeDelete: Failed to track dependency - {ex.Message}");
            }
        }

        /// <summary>
        /// Build dependency graph from NX part
        /// </summary>
        public void BuildDependencyGraph(Part part)
        {
            _threadSafety.ExecuteNXOperation("BuildDependencyGraph", () =>
            {
                Logger.Log("SafeDelete: Building dependency graph...");
                _dependencyGraph.Clear();

                try
                {
                    // Track feature dependencies
                    foreach (Feature feature in part.Features)
                    {
                        try
                        {
                            // Get parent features
                            NXObject[] parents = feature.GetParents();
                            foreach (NXObject parent in parents)
                            {
                                TrackDependency(feature, parent);
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.LogWarning($"SafeDelete: Failed to get parents for feature - {ex.Message}");
                        }
                    }

                    Logger.Log($"SafeDelete: Dependency graph built - {_dependencyGraph.Count} objects tracked");
                }
                catch (Exception ex)
                {
                    Logger.LogError($"SafeDelete: Failed to build dependency graph - {ex.Message}");
                }
            });
        }

        // ============================================================
        // SAFE DELETION
        // ============================================================

        /// <summary>
        /// Delete object safely with dependency checking
        /// </summary>
        public DeleteResult DeleteSafe(NXObject obj)
        {
            if (obj == null)
            {
                return new DeleteResult
                {
                    Success = false,
                    ErrorMessage = "Object is null"
                };
            }

            return _threadSafety.ExecuteNXOperation("DeleteSafe", () =>
            {
                DeleteResult result = new DeleteResult
                {
                    ObjectTag = obj.Tag,
                    ObjectType = obj.GetType().Name
                };

                try
                {
                    // Check if already deleted
                    if (_deletedObjects.Contains(obj.Tag))
                    {
                        result.Success = false;
                        result.ErrorMessage = "Object already deleted";
                        return result;
                    }

                    // Find dependents (objects that depend on this object)
                    List<Tag> dependents = FindDependents(obj.Tag);

                    if (dependents.Count > 0)
                    {
                        Logger.LogWarning($"SafeDelete: Object has {dependents.Count} dependents - deleting in reverse order");
                        result.DependentsDeleted = dependents.Count;

                        // Delete dependents first (reverse order)
                        foreach (Tag dependentTag in dependents)
                        {
                            try
                            {
                                NXObject dependent = NXObjectManager.Get(dependentTag);
                                if (dependent != null && !_deletedObjects.Contains(dependentTag))
                                {
                                    DeleteSafe(dependent);
                                }
                            }
                            catch (Exception ex)
                            {
                                Logger.LogWarning($"SafeDelete: Failed to delete dependent - {ex.Message}");
                            }
                        }
                    }

                    // Now safe to delete this object
                    Session session = NXSession.Instance.GetSession();
                    session.UpdateManager.AddObjectsToDeleteList(new NXObject[] { obj });
                    session.UpdateManager.DoUpdate(session.UpdateManager.NewestVisibleMark);

                    // Mark as deleted
                    _deletedObjects.Add(obj.Tag);
                    result.Success = true;

                    Logger.Log($"SafeDelete: Deleted {obj.GetType().Name} (Tag: {obj.Tag})");
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.ErrorMessage = ex.Message;
                    Logger.LogError($"SafeDelete: Failed to delete object - {ex.Message}");
                }

                return result;
            });
        }

        /// <summary>
        /// Delete multiple objects safely in reverse dependency order
        /// </summary>
        public BatchDeleteResult DeleteBatch(List<NXObject> objects)
        {
            return _threadSafety.ExecuteNXOperation("DeleteBatch", () =>
            {
                Logger.Log($"SafeDelete: Batch delete of {objects.Count} objects");

                BatchDeleteResult result = new BatchDeleteResult
                {
                    TotalObjects = objects.Count
                };

                try
                {
                    // Sort objects in reverse dependency order
                    List<NXObject> sortedObjects = SortByDependencyReverse(objects);

                    Logger.Log($"SafeDelete: Sorted {sortedObjects.Count} objects for deletion");

                    // Delete in order
                    foreach (NXObject obj in sortedObjects)
                    {
                        try
                        {
                            DeleteResult deleteResult = DeleteSafe(obj);
                            if (deleteResult.Success)
                            {
                                result.SuccessCount++;
                            }
                            else
                            {
                                result.FailureCount++;
                                result.Errors.Add($"{obj.GetType().Name}: {deleteResult.ErrorMessage}");
                            }
                        }
                        catch (Exception ex)
                        {
                            result.FailureCount++;
                            result.Errors.Add($"{obj.GetType().Name}: {ex.Message}");
                        }
                    }

                    result.Success = result.FailureCount == 0;
                    Logger.Log($"SafeDelete: Batch complete - {result.SuccessCount} succeeded, {result.FailureCount} failed");
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.Errors.Add($"Batch delete failed: {ex.Message}");
                    Logger.LogError($"SafeDelete: Batch delete failed - {ex.Message}");
                }

                return result;
            });
        }

        // ============================================================
        // DEPENDENCY ANALYSIS
        // ============================================================

        /// <summary>
        /// Find all objects that depend on this object
        /// </summary>
        private List<Tag> FindDependents(Tag objectTag)
        {
            List<Tag> dependents = new List<Tag>();

            foreach (var kvp in _dependencyGraph)
            {
                if (kvp.Value.Contains(objectTag))
                {
                    dependents.Add(kvp.Key);
                }
            }

            return dependents;
        }

        /// <summary>
        /// Sort objects in reverse dependency order (dependents first)
        /// </summary>
        private List<NXObject> SortByDependencyReverse(List<NXObject> objects)
        {
            List<NXObject> sorted = new List<NXObject>();
            HashSet<Tag> processed = new HashSet<Tag>();

            // Process each object
            foreach (NXObject obj in objects)
            {
                if (!processed.Contains(obj.Tag))
                {
                    AddWithDependents(obj, sorted, processed);
                }
            }

            return sorted;
        }

        /// <summary>
        /// Recursively add object and its dependents
        /// </summary>
        private void AddWithDependents(NXObject obj, List<NXObject> sorted, HashSet<Tag> processed)
        {
            if (processed.Contains(obj.Tag))
                return;

            // Find dependents
            List<Tag> dependents = FindDependents(obj.Tag);

            // Add dependents first (recursive)
            foreach (Tag dependentTag in dependents)
            {
                try
                {
                    NXObject dependent = NXObjectManager.Get(dependentTag);
                    if (dependent != null && !processed.Contains(dependentTag))
                    {
                        AddWithDependents(dependent, sorted, processed);
                    }
                }
                catch
                {
                    // Object may not exist anymore
                }
            }

            // Add this object
            sorted.Add(obj);
            processed.Add(obj.Tag);
        }

        /// <summary>
        /// Check if object can be safely deleted
        /// </summary>
        public bool CanDeleteSafely(NXObject obj)
        {
            if (obj == null)
                return false;

            try
            {
                // Check if already deleted
                if (_deletedObjects.Contains(obj.Tag))
                    return false;

                // Check for dependents
                List<Tag> dependents = FindDependents(obj.Tag);

                // Can delete if no dependents or all dependents are already deleted
                foreach (Tag dependentTag in dependents)
                {
                    if (!_deletedObjects.Contains(dependentTag))
                    {
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        // ============================================================
        // CLEANUP
        // ============================================================

        /// <summary>
        /// Clear deletion tracking
        /// </summary>
        public void ClearDeletedTracking()
        {
            _deletedObjects.Clear();
            Logger.Log("SafeDelete: Cleared deleted object tracking");
        }

        /// <summary>
        /// Clear dependency graph
        /// </summary>
        public void ClearDependencyGraph()
        {
            _dependencyGraph.Clear();
            Logger.Log("SafeDelete: Cleared dependency graph");
        }

        /// <summary>
        /// Clear all tracking
        /// </summary>
        public void ClearAll()
        {
            ClearDeletedTracking();
            ClearDependencyGraph();
            Logger.Log("SafeDelete: Cleared all tracking");
        }

        // ============================================================
        // STATISTICS
        // ============================================================

        /// <summary>
        /// Get deletion statistics
        /// </summary>
        public DeleteStats GetStats()
        {
            return new DeleteStats
            {
                TotalDeleted = _deletedObjects.Count,
                DependenciesTracked = _dependencyGraph.Count,
                TotalDependencies = _dependencyGraph.Values.Sum(list => list.Count)
            };
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    public class DeleteResult
    {
        public bool Success { get; set; }
        public Tag ObjectTag { get; set; }
        public string ObjectType { get; set; }
        public int DependentsDeleted { get; set; }
        public string ErrorMessage { get; set; }

        public override string ToString()
        {
            return Success ? 
                $"Deleted {ObjectType} (Dependents: {DependentsDeleted})" : 
                $"Failed to delete {ObjectType}: {ErrorMessage}";
        }
    }

    public class BatchDeleteResult
    {
        public bool Success { get; set; }
        public int TotalObjects { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public List<string> Errors { get; set; }

        public BatchDeleteResult()
        {
            Errors = new List<string>();
        }

        public override string ToString()
        {
            return $"Batch Delete: {SuccessCount}/{TotalObjects} succeeded, {FailureCount} failed";
        }
    }

    public class DeleteStats
    {
        public int TotalDeleted { get; set; }
        public int DependenciesTracked { get; set; }
        public int TotalDependencies { get; set; }

        public override string ToString()
        {
            return $"Deleted: {TotalDeleted}, Dependencies: {TotalDependencies} tracked across {DependenciesTracked} objects";
        }
    }
}
