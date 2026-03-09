using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace AkilaFPS.WaveSystem
{
    /// <summary>
    /// Manages object pools for different enemy types using Unity's ObjectPool system.
    /// Prevents GC allocations by reusing enemy instances.
    /// Follows SOLID principles: Single Responsibility (manages pooling only).
    /// </summary>
    public class EnemyPoolManager
    {
        private readonly Dictionary<GameObject, ObjectPool<IPoolable>> _pools;
        private readonly Transform _poolParent;
        private readonly int _defaultCapacity;
        private readonly int _maxSize;

        /// <summary>
        /// Creates a new EnemyPoolManager.
        /// </summary>
        /// <param name="poolParent">Parent transform for pooled objects (for organization)</param>
        /// <param name="defaultCapacity">Initial pool capacity per enemy type (should be >= largest wave)</param>
        /// <param name="maxSize">Maximum pool size per enemy type (should be 2-3x largest wave)</param>
        public EnemyPoolManager(Transform poolParent, int defaultCapacity = 40, int maxSize = 100)
        {
            _pools = new Dictionary<GameObject, ObjectPool<IPoolable>>();
            _poolParent = poolParent;
            _defaultCapacity = defaultCapacity;
            _maxSize = maxSize;
        }

        /// <summary>
        /// Gets or creates a pool for the specified enemy prefab.
        /// </summary>
        private ObjectPool<IPoolable> GetOrCreatePool(GameObject prefab)
        {
            if (_pools.TryGetValue(prefab, out var existingPool))
            {
                return existingPool;
            }

            // Validate prefab has IPoolable component
            var poolableComponent = prefab.GetComponent<IPoolable>();
            if (poolableComponent == null)
            {
                Debug.LogError($"Enemy prefab '{prefab.name}' does not have a component implementing IPoolable!");
                return null;
            }

            // Create new pool
            var newPool = new ObjectPool<IPoolable>(
                createFunc: () => CreatePooledObject(prefab),
                actionOnGet: OnGetFromPool,
                actionOnRelease: OnReturnToPool,
                actionOnDestroy: OnDestroyPooledObject,
                collectionCheck: true,
                defaultCapacity: _defaultCapacity,
                maxSize: _maxSize
            );

            _pools[prefab] = newPool;
            Debug.Log($"Created object pool for enemy type: {prefab.name} (Capacity: {_defaultCapacity}, Max: {_maxSize})");

            return newPool;
        }

        /// <summary>
        /// Spawns an enemy from the pool.
        /// </summary>
        /// <param name="prefab">Enemy prefab to spawn</param>
        /// <param name="position">Spawn position</param>
        /// <param name="rotation">Spawn rotation</param>
        /// <param name="difficultyMultiplier">Difficulty scaling</param>
        /// <returns>The spawned IPoolable instance</returns>
        public IPoolable Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float difficultyMultiplier)
        {
            if (prefab == null)
            {
                Debug.LogError("Cannot spawn null prefab!");
                return null;
            }

            var pool = GetOrCreatePool(prefab);
            if (pool == null)
            {
                return null;
            }

            var instance = pool.Get();
            
            // Critical null check after pool.Get()
            if (instance == null)
            {
                Debug.LogError($"Pool.Get() returned null for prefab '{prefab.name}'! Check CreatePooledObject().");
                return null;
            }
            
            var go = instance.GetGameObject();
            if (go == null)
            {
                Debug.LogError($"IPoolable.GetGameObject() returned null for prefab '{prefab.name}'!");
                return null;
            }
            
            // Find nearest NavMesh position to avoid "not close enough" warnings
            Vector3 spawnPosition = position;
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 10f, UnityEngine.AI.NavMesh.AllAreas))
            {
                spawnPosition = hit.position;
            }
            else
            {
                Debug.LogWarning($"Spawn position {position} is not within 10 units of NavMesh! Enemy may not be able to move.");
            }
            
            // CRITICAL ORDER:
            // 1. Set position/rotation while GameObject is still inactive (from pool)
            go.transform.SetPositionAndRotation(spawnPosition, rotation);
            
            // 2. Activate GameObject so components can initialize
            go.SetActive(true);
            
            // 3. Call OnSpawnedFromPool to reset all components (now active and positioned)
            instance.OnSpawnedFromPool(spawnPosition, rotation, difficultyMultiplier);

            return instance;
        }

        /// <summary>
        /// Returns an enemy to the pool.
        /// </summary>
        /// <param name="prefab">The original prefab type</param>
        /// <param name="instance">The instance to return</param>
        public void ReturnToPool(GameObject prefab, IPoolable instance)
        {
            if (prefab == null || instance == null)
            {
                Debug.LogWarning("Cannot return null object to pool!");
                return;
            }

            if (_pools.TryGetValue(prefab, out var pool))
            {
                pool.Release(instance);
            }
            else
            {
                Debug.LogWarning($"No pool found for prefab '{prefab.name}'. Destroying instance instead.");
                if (instance.GetGameObject() != null)
                {
                    UnityEngine.Object.Destroy(instance.GetGameObject());
                }
            }
        }

        /// <summary>
        /// Clears all pools and destroys all pooled objects.
        /// </summary>
        public void ClearAllPools()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Clear();
            }
            _pools.Clear();
            Debug.Log("All enemy pools cleared.");
        }

        /// <summary>
        /// Pre-warms a pool by creating instances in advance.
        /// </summary>
        /// <param name="prefab">Enemy prefab to pre-warm</param>
        /// <param name="count">Number of instances to create</param>
        public void PreWarmPool(GameObject prefab, int count)
        {
            var pool = GetOrCreatePool(prefab);
            if (pool == null) return;

            var temp = new List<IPoolable>(count);
            for (int i = 0; i < count; i++)
            {
                temp.Add(pool.Get());
            }

            foreach (var instance in temp)
            {
                pool.Release(instance);
            }

            Debug.Log($"Pre-warmed pool for '{prefab.name}' with {count} instances.");
        }

        #region Pool Callbacks

        private IPoolable CreatePooledObject(GameObject prefab)
        {
            var instance = UnityEngine.Object.Instantiate(prefab, _poolParent);
            instance.name = $"{prefab.name} (Pooled)";
            instance.SetActive(false);

            // Disable NavMeshAgent immediately to prevent "not close to NavMesh" warnings
            var agent = instance.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = false;
            }

            var poolable = instance.GetComponent<IPoolable>();
            if (poolable == null)
            {
                Debug.LogError($"Instantiated object '{instance.name}' does not have IPoolable component!");
                UnityEngine.Object.Destroy(instance);
                return null;
            }

            return poolable;
        }

        private void OnGetFromPool(IPoolable instance)
        {
            // Object is activated in Spawn method after position/rotation are set
        }

        private void OnReturnToPool(IPoolable instance)
        {
            if (instance == null) return;

            // Call OnReturnedToPool to clean up the instance
            instance.OnReturnedToPool();
            
            var go = instance.GetGameObject();
            if (go != null)
            {
                // Disable immediately to prevent any further updates
                go.SetActive(false);
                
                // Move back to pool parent for organization
                go.transform.SetParent(_poolParent);
                
                // Additional safety: ensure position is reset to avoid NavMesh warnings
                go.transform.position = Vector3.zero;
            }
        }

        private void OnDestroyPooledObject(IPoolable instance)
        {
            if (instance?.GetGameObject() != null)
            {
                UnityEngine.Object.Destroy(instance.GetGameObject());
            }
        }

        #endregion
    }
}
