using System;
using System.Collections.Generic;
using NXOpen;
using NXCadAgent.Core;

namespace NXCadAgent.Application
{
    /// <summary>
    /// STEP 10: NX Object Cache
    /// Caches frequently used NX objects (planes, parts, datums)
    /// Reduces repeated NX API calls for performance
    /// </summary>
    public class NXObjectCache
    {
        private static NXObjectCache _instance;
        private static readonly object _lock = new object();

        private Dictionary<string, CachedObject> _cache;
        private TimeSpan _cacheExpiry = TimeSpan.FromMinutes(5);
        private int _maxCacheSize = 100;
        private int _hitCount = 0;
        private int _missCount = 0;

        private NXObjectCache()
        {
            _cache = new Dictionary<string, CachedObject>();
        }

        public static NXObjectCache Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new NXObjectCache();
                        }
                    }
                }
                return _instance;
            }
        }

        // ============================================================
        // CACHE OPERATIONS
        // ============================================================

        /// <summary>
        /// Get object from cache or create using factory
        /// </summary>
        public T GetOrCreate<T>(string key, Func<T> factory) where T : class
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Cache key cannot be empty");

            lock (_lock)
            {
                // Check if cached and not expired
                if (_cache.ContainsKey(key))
                {
                    CachedObject cached = _cache[key];
                    
                    if (!cached.IsExpired(_cacheExpiry))
                    {
                        _hitCount++;
                        Logger.Log($"Cache: HIT for '{key}' (Age: {cached.Age.TotalSeconds:F1}s)");
                        return cached.Object as T;
                    }
                    else
                    {
                        // Expired - remove
                        _cache.Remove(key);
                        Logger.Log($"Cache: EXPIRED '{key}'");
                    }
                }

                // Cache miss - create new
                _missCount++;
                Logger.Log($"Cache: MISS for '{key}' - creating new");

                T obj = factory();
                
                if (obj != null)
                {
                    // Add to cache
                    if (_cache.Count >= _maxCacheSize)
                    {
                        EvictOldest();
                    }

                    _cache[key] = new CachedObject
                    {
                        Key = key,
                        Object = obj,
                        CreationTime = DateTime.Now
                    };

                    Logger.Log($"Cache: STORED '{key}'");
                }

                return obj;
            }
        }

        /// <summary>
        /// Get object from cache (returns null if not found)
        /// </summary>
        public T Get<T>(string key) where T : class
        {
            if (string.IsNullOrEmpty(key))
                return null;

            lock (_lock)
            {
                if (_cache.ContainsKey(key))
                {
                    CachedObject cached = _cache[key];
                    
                    if (!cached.IsExpired(_cacheExpiry))
                    {
                        _hitCount++;
                        return cached.Object as T;
                    }
                    else
                    {
                        _cache.Remove(key);
                    }
                }

                _missCount++;
                return null;
            }
        }

        /// <summary>
        /// Put object in cache
        /// </summary>
        public void Put<T>(string key, T obj) where T : class
        {
            if (string.IsNullOrEmpty(key) || obj == null)
                return;

            lock (_lock)
            {
                if (_cache.Count >= _maxCacheSize)
                {
                    EvictOldest();
                }

                _cache[key] = new CachedObject
                {
                    Key = key,
                    Object = obj,
                    CreationTime = DateTime.Now
                };

                Logger.Log($"Cache: PUT '{key}'");
            }
        }

        /// <summary>
        /// Remove object from cache
        /// </summary>
        public void Remove(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;

            lock (_lock)
            {
                if (_cache.ContainsKey(key))
                {
                    _cache.Remove(key);
                    Logger.Log($"Cache: REMOVED '{key}'");
                }
            }
        }

        /// <summary>
        /// Check if key exists in cache
        /// </summary>
        public bool Contains(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;

            lock (_lock)
            {
                if (_cache.ContainsKey(key))
                {
                    CachedObject cached = _cache[key];
                    return !cached.IsExpired(_cacheExpiry);
                }
                return false;
            }
        }

        // ============================================================
        // SPECIALIZED CACHE METHODS
        // ============================================================

        /// <summary>
        /// Cache XY plane
        /// </summary>
        public Plane GetXYPlane(Func<Plane> factory)
        {
            return GetOrCreate("Plane_XY", factory);
        }

        /// <summary>
        /// Cache YZ plane
        /// </summary>
        public Plane GetYZPlane(Func<Plane> factory)
        {
            return GetOrCreate("Plane_YZ", factory);
        }

        /// <summary>
        /// Cache XZ plane
        /// </summary>
        public Plane GetXZPlane(Func<Plane> factory)
        {
            return GetOrCreate("Plane_XZ", factory);
        }

        /// <summary>
        /// Cache work part
        /// </summary>
        public Part GetWorkPart(Func<Part> factory)
        {
            return GetOrCreate("WorkPart", factory);
        }

        /// <summary>
        /// Cache datum axis
        /// </summary>
        public DatumAxis GetDatumAxis(string axisName, Func<DatumAxis> factory)
        {
            return GetOrCreate($"DatumAxis_{axisName}", factory);
        }

        // ============================================================
        // CACHE MANAGEMENT
        // ============================================================

        /// <summary>
        /// Clear all cached objects
        /// </summary>
        public void Clear()
        {
            lock (_lock)
            {
                int count = _cache.Count;
                _cache.Clear();
                Logger.Log($"Cache: CLEARED {count} objects");
            }
        }

        /// <summary>
        /// Clear expired objects
        /// </summary>
        public int ClearExpired()
        {
            lock (_lock)
            {
                List<string> expiredKeys = new List<string>();

                foreach (var kvp in _cache)
                {
                    if (kvp.Value.IsExpired(_cacheExpiry))
                    {
                        expiredKeys.Add(kvp.Key);
                    }
                }

                foreach (string key in expiredKeys)
                {
                    _cache.Remove(key);
                }

                if (expiredKeys.Count > 0)
                {
                    Logger.Log($"Cache: CLEARED {expiredKeys.Count} expired objects");
                }

                return expiredKeys.Count;
            }
        }

        /// <summary>
        /// Evict oldest cached object
        /// </summary>
        private void EvictOldest()
        {
            if (_cache.Count == 0)
                return;

            string oldestKey = null;
            DateTime oldestTime = DateTime.MaxValue;

            foreach (var kvp in _cache)
            {
                if (kvp.Value.CreationTime < oldestTime)
                {
                    oldestTime = kvp.Value.CreationTime;
                    oldestKey = kvp.Key;
                }
            }

            if (oldestKey != null)
            {
                _cache.Remove(oldestKey);
                Logger.Log($"Cache: EVICTED oldest '{oldestKey}'");
            }
        }

        // ============================================================
        // STATISTICS
        // ============================================================

        /// <summary>
        /// Get cache statistics
        /// </summary>
        public CacheStats GetStats()
        {
            lock (_lock)
            {
                int totalRequests = _hitCount + _missCount;
                double hitRate = totalRequests > 0 ? (_hitCount / (double)totalRequests) * 100 : 0;

                return new CacheStats
                {
                    Size = _cache.Count,
                    MaxSize = _maxCacheSize,
                    HitCount = _hitCount,
                    MissCount = _missCount,
                    HitRate = hitRate,
                    ExpiryMinutes = _cacheExpiry.TotalMinutes
                };
            }
        }

        /// <summary>
        /// Reset statistics
        /// </summary>
        public void ResetStats()
        {
            lock (_lock)
            {
                _hitCount = 0;
                _missCount = 0;
                Logger.Log("Cache: Statistics reset");
            }
        }

        // ============================================================
        // CONFIGURATION
        // ============================================================

        /// <summary>
        /// Set cache expiry time
        /// </summary>
        public void SetExpiry(TimeSpan expiry)
        {
            _cacheExpiry = expiry;
            Logger.Log($"Cache: Expiry set to {expiry.TotalMinutes:F1} minutes");
        }

        /// <summary>
        /// Set maximum cache size
        /// </summary>
        public void SetMaxSize(int maxSize)
        {
            if (maxSize < 1)
                throw new ArgumentException("Max size must be at least 1");

            _maxCacheSize = maxSize;
            Logger.Log($"Cache: Max size set to {maxSize}");

            // Evict excess if needed
            lock (_lock)
            {
                while (_cache.Count > _maxCacheSize)
                {
                    EvictOldest();
                }
            }
        }

        /// <summary>
        /// Get all cached keys
        /// </summary>
        public List<string> GetCachedKeys()
        {
            lock (_lock)
            {
                return new List<string>(_cache.Keys);
            }
        }
    }

    // ============================================================
    // DATA STRUCTURES
    // ============================================================

    internal class CachedObject
    {
        public string Key { get; set; }
        public object Object { get; set; }
        public DateTime CreationTime { get; set; }

        public TimeSpan Age => DateTime.Now - CreationTime;

        public bool IsExpired(TimeSpan expiry)
        {
            return Age > expiry;
        }
    }

    public class CacheStats
    {
        public int Size { get; set; }
        public int MaxSize { get; set; }
        public int HitCount { get; set; }
        public int MissCount { get; set; }
        public double HitRate { get; set; }
        public double ExpiryMinutes { get; set; }

        public override string ToString()
        {
            return $"Cache: {Size}/{MaxSize} objects, Hit rate: {HitRate:F1}% ({HitCount} hits, {MissCount} misses)";
        }
    }
}
