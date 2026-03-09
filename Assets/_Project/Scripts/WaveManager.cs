using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;

namespace AkilaFPS.WaveSystem
{
    /// <summary>
    /// Main controller for the wave spawning system.
    /// Reads data from LevelWaveSettings ScriptableObject and spawns enemies using object pooling.
    /// 
    /// SETUP INSTRUCTIONS:
    /// 1. Add this component to a GameObject in your level scene.
    /// 2. Assign a LevelWaveSettings ScriptableObject to the "Wave Settings" field.
    /// 3. Assign spawn point transforms to the "Spawn Points" array.
    /// 4. Subscribe to events (OnWaveStarted, OnWaveEnded, OnAllWavesCompleted) from other systems.
    /// 
    /// EVENTS:
    /// - OnWaveStarted: Fired when a wave begins (provides wave index and WaveData).
    /// - OnWaveEnded: Fired when all enemies in a wave are spawned (provides wave index).
    /// - OnAllWavesCompleted: Fired when all waves are completed.
    /// - OnEnemySpawned: Fired each time an enemy is spawned (provides IPoolable instance).
    /// - OnEnemyDied: Call this event from enemy scripts when they die to track wave completion.
    /// 
    /// EXAMPLE EVENT SUBSCRIPTION (from another script):
    /// <code>
    /// private void Start()
    /// {
    ///     var waveManager = FindObjectOfType&lt;WaveManager&gt;(); // Or use dependency injection
    ///     waveManager.OnWaveStarted += HandleWaveStarted;
    ///     waveManager.OnWaveEnded += HandleWaveEnded;
    ///     waveManager.OnAllWavesCompleted += HandleAllWavesCompleted;
    /// }
    /// 
    /// private void HandleWaveStarted(int waveIndex, WaveData waveData)
    /// {
    ///     Debug.Log($"Wave {waveIndex} started: {waveData.WaveName}");
    /// }
    /// </code>
    /// </summary>
    [RequireComponent(typeof(Transform))]
    public class WaveManager : MonoBehaviour
    {
        #region Inspector Fields

        [BoxGroup("Configuration")]
        [Required("Wave settings ScriptableObject is required")]
        [AssetsOnly]
        [Tooltip("The ScriptableObject containing all wave data for this level")]
        [SerializeField] private LevelWaveSettings waveSettings;

        [BoxGroup("Configuration")]
        [Required("At least one spawn point is required")]
        [Tooltip("Array of spawn point transforms. SpawnGroup.SpawnPointIndex refers to these.")]
        [SerializeField] private Transform[] spawnPoints;

        [BoxGroup("Configuration")]
        [Tooltip("If true, waves will start automatically on Start()")]
        [SerializeField] private bool autoStartWaves = true;

        [BoxGroup("Pool Settings")]
        [MinValue(5)]
        [Tooltip("Default capacity for each enemy pool. Set this >= your largest wave size to avoid runtime expansion.")]
        [SerializeField] private int poolDefaultCapacity = 40;

        [BoxGroup("Pool Settings")]
        [MinValue(10)]
        [Tooltip("Maximum size for each enemy pool. Should be 2-3x your largest wave for buffer.")]
        [SerializeField] private int poolMaxSize = 100;

        [BoxGroup("Pool Settings")]
        [Tooltip("If true, pools will be pre-warmed on Start() based on wave data")]
        [SerializeField] private bool preWarmPools = true;

        [BoxGroup("Debug")]
        [Tooltip("Enable detailed logging for debugging")]
        [SerializeField] private bool debugMode = false;

        #endregion

        #region Events

        /// <summary>
        /// Fired when a wave starts.
        /// Parameters: (int waveIndex, WaveData waveData)
        /// </summary>
        public event Action<int, WaveData> OnWaveStarted;

        /// <summary>
        /// Fired when all spawn groups in a wave have completed spawning.
        /// Parameters: (int waveIndex)
        /// Note: Enemies may still be alive. Use OnAllEnemiesCleared to detect when all are dead.
        /// </summary>
        public event Action<int> OnWaveEnded;

        /// <summary>
        /// Fired when all waves have been completed.
        /// </summary>
        public event Action OnAllWavesCompleted;

        /// <summary>
        /// Fired when an enemy is spawned.
        /// Parameters: (IPoolable enemy, int waveIndex, Vector3 spawnPosition)
        /// </summary>
        public event Action<IPoolable, int, Vector3> OnEnemySpawned;

        /// <summary>
        /// Subscribe to this event from enemy scripts to notify when they die.
        /// The WaveManager tracks this to fire OnAllEnemiesCleared.
        /// Parameters: (IPoolable enemy)
        /// 
        /// USAGE IN ENEMY SCRIPT:
        /// <code>
        /// public class Enemy : MonoBehaviour, IPoolable
        /// {
        ///     private WaveManager waveManager;
        ///     
        ///     public void Initialize(WaveManager manager)
        ///     {
        ///         waveManager = manager;
        ///     }
        ///     
        ///     private void Die()
        ///     {
        ///         waveManager?.NotifyEnemyDied(this);
        ///     }
        /// }
        /// </code>
        /// </summary>
        public event Action<IPoolable> OnEnemyDied;

        /// <summary>
        /// Fired when all enemies in the current wave are cleared (dead).
        /// Parameters: (int waveIndex)
        /// </summary>
        public event Action<int> OnAllEnemiesCleared;

        #endregion

        #region Private Fields

        private EnemyPoolManager _poolManager;
        private Transform _poolParent;
        private int _currentWaveIndex = -1;
        private bool _isSpawning = false;
        private readonly HashSet<IPoolable> _activeEnemies = new HashSet<IPoolable>();
        private readonly Dictionary<IPoolable, GameObject> _enemyPrefabMap = new Dictionary<IPoolable, GameObject>();

        #endregion

        #region Runtime Properties

        [FoldoutGroup("Runtime Info", expanded: false)]
        [ShowInInspector]
        [ReadOnly]
        [PropertyOrder(100)]
        private int CurrentWaveIndex => _currentWaveIndex;

        [FoldoutGroup("Runtime Info")]
        [ShowInInspector]
        [ReadOnly]
        [PropertyOrder(101)]
        private int TotalWaves => waveSettings != null ? waveSettings.Waves.Count : 0;

        [FoldoutGroup("Runtime Info")]
        [ShowInInspector]
        [ReadOnly]
        [PropertyOrder(102)]
        private int ActiveEnemyCount => _activeEnemies.Count;

        [FoldoutGroup("Runtime Info")]
        [ShowInInspector]
        [ReadOnly]
        [PropertyOrder(103)]
        private bool IsSpawning => _isSpawning;

        [FoldoutGroup("Runtime Info")]
        [ShowInInspector]
        [ReadOnly]
        [PropertyOrder(104)]
        private string CurrentWaveName
        {
            get
            {
                if (waveSettings == null || _currentWaveIndex < 0 || _currentWaveIndex >= waveSettings.Waves.Count)
                    return "None";
                return waveSettings.Waves[_currentWaveIndex].WaveName;
            }
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Validate first, only proceed if valid
            if (!ValidateSetup())
            {
                return; // Component disabled, don't initialize
            }
            
            InitializePooling();
            SubscribeToEvents();
        }

        private void Start()
        {
            if (preWarmPools)
            {
                PreWarmAllPools();
            }

            if (autoStartWaves)
            {
                StartWaves();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            _poolManager?.ClearAllPools();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Starts the wave sequence from the beginning.
        /// </summary>
        [Button(ButtonSizes.Large, Name = "Start Waves")]
        [GUIColor(0.3f, 1f, 0.3f)]
        [PropertyOrder(1)]
        public void StartWaves()
        {
            if (_isSpawning)
            {
                LogWarning("Waves are already running!");
                return;
            }

            _currentWaveIndex = -1;
            StartCoroutine(WaveSequenceCoroutine());
        }

        /// <summary>
        /// Stops the current wave sequence.
        /// </summary>
        [Button(ButtonSizes.Medium, Name = "Stop Waves")]
        [GUIColor(1f, 0.3f, 0.3f)]
        [PropertyOrder(2)]
        public void StopWaves()
        {
            StopAllCoroutines();
            _isSpawning = false;
            
            // Clear tracking to prevent memory leaks
            _activeEnemies.Clear();
            _enemyPrefabMap.Clear();
            
            LogDebug("Wave sequence stopped and tracking cleared.");
        }

        /// <summary>
        /// Manually starts a specific wave by index.
        /// </summary>
        public void StartSpecificWave(int waveIndex)
        {
            if (waveSettings == null || waveIndex < 0 || waveIndex >= waveSettings.Waves.Count)
            {
                LogWarning($"Invalid wave index: {waveIndex}");
                return;
            }

            StopWaves();
            _currentWaveIndex = waveIndex - 1; // Will be incremented in coroutine
            StartCoroutine(WaveSequenceCoroutine());
        }

        /// <summary>
        /// Clears all active enemies and returns them to the pool.
        /// </summary>
        [Button(ButtonSizes.Medium, Name = "Clear All Enemies")]
        [GUIColor(1f, 0.6f, 0f)]
        [PropertyOrder(3)]
        public void ClearAllEnemies()
        {
            var enemiesToReturn = new List<IPoolable>(_activeEnemies);
            foreach (var enemy in enemiesToReturn)
            {
                ReturnEnemyToPool(enemy);
            }
            _activeEnemies.Clear();
            LogDebug("All enemies cleared.");
        }

        /// <summary>
        /// Notifies the WaveManager that an enemy has died.
        /// Call this method from enemy scripts instead of invoking the event directly.
        /// Example: waveManager.NotifyEnemyDied(this);
        /// </summary>
        /// <param name="enemy">The enemy that died</param>
        public void NotifyEnemyDied(IPoolable enemy)
        {
            OnEnemyDied?.Invoke(enemy);
        }

        #endregion

        #region Wave Management

        private IEnumerator WaveSequenceCoroutine()
        {
            _isSpawning = true;

            while (_currentWaveIndex < waveSettings.Waves.Count - 1)
            {
                _currentWaveIndex++;
                var wave = waveSettings.Waves[_currentWaveIndex];

                // Delay before wave
                if (wave.DelayBeforeWaveStart > 0)
                {
                    LogDebug($"Waiting {wave.DelayBeforeWaveStart}s before wave {_currentWaveIndex}...");
                    yield return new WaitForSeconds(wave.DelayBeforeWaveStart);
                }

                // Start wave
                LogDebug($"Starting Wave {_currentWaveIndex}: {wave.WaveName}");
                OnWaveStarted?.Invoke(_currentWaveIndex, wave);

                // Spawn all groups in this wave
                yield return StartCoroutine(SpawnWaveCoroutine(wave));

                // Wave ended (all spawned, but may still be alive)
                LogDebug($"Wave {_currentWaveIndex} spawning completed.");
                OnWaveEnded?.Invoke(_currentWaveIndex);

                // Optional: Wait for all enemies to be cleared before starting next wave
                // Uncomment if you want waves to wait for enemies to die:
                // yield return new WaitUntil(() => _activeEnemies.Count == 0);
            }

            _isSpawning = false;
            LogDebug("All waves completed!");
            OnAllWavesCompleted?.Invoke();

            // === LEVEL MANAGER: Notify all waves have finished spawning ===
            AkilaFPS.LevelManager.Instance?.NotifyAllWavesSpawned();
        }

        private IEnumerator SpawnWaveCoroutine(WaveData wave)
        {
            if (wave == null || wave.SpawnGroups == null || wave.SpawnGroups.Count == 0)
            {
                LogWarning($"Wave '{wave?.WaveName ?? "Unknown"}' has no spawn groups!");
                yield break;
            }

            // Start all spawn groups in parallel
            var groupCoroutines = new List<Coroutine>();
            foreach (var group in wave.SpawnGroups)
            {
                // Null check for group
                if (group != null)
                {
                    groupCoroutines.Add(StartCoroutine(SpawnGroupCoroutine(group)));
                }
            }

            // Wait for all groups to finish
            foreach (var coroutine in groupCoroutines)
            {
                yield return coroutine;
            }
        }

        private IEnumerator SpawnGroupCoroutine(SpawnGroup group)
        {
            if (!ValidateSpawnGroup(group))
            {
                yield break;
            }

            var spawnPoint = spawnPoints[group.SpawnPointIndex];

            for (int i = 0; i < group.Count; i++)
            {
                SpawnEnemy(group.EnemyPrefab, spawnPoint, group.DifficultyMultiplier);

                if (i < group.Count - 1) // Don't wait after last spawn
                {
                    yield return new WaitForSeconds(group.SpawnDelay);
                }
            }
        }

        private void SpawnEnemy(GameObject enemyPrefab, Transform spawnPoint, float difficultyMultiplier)
        {
            var enemy = _poolManager.Spawn(
                enemyPrefab,
                spawnPoint.position,
                spawnPoint.rotation,
                difficultyMultiplier
            );

            if (enemy != null)
            {
                _activeEnemies.Add(enemy);
                _enemyPrefabMap[enemy] = enemyPrefab;

                LogDebug($"Spawned {enemyPrefab.name} at {spawnPoint.name} (Difficulty: {difficultyMultiplier:F1}x)");
                OnEnemySpawned?.Invoke(enemy, _currentWaveIndex, spawnPoint.position);
            }
        }

        #endregion

        #region Enemy Lifecycle

        private void HandleEnemyDied(IPoolable enemy)
        {
            if (enemy == null || !_activeEnemies.Contains(enemy))
            {
                return;
            }

            _activeEnemies.Remove(enemy);
            ReturnEnemyToPool(enemy);

            LogDebug($"Enemy died. Remaining: {_activeEnemies.Count}");

            // Check if all enemies cleared (removed !_isSpawning check to fix race condition)
            if (_activeEnemies.Count == 0)
            {
                OnAllEnemiesCleared?.Invoke(_currentWaveIndex);
                LogDebug($"All enemies cleared for wave {_currentWaveIndex}!");

                // === LEVEL MANAGER: Notify all enemies have been cleared ===
                AkilaFPS.LevelManager.Instance?.NotifyAllEnemiesCleared();
            }
        }

        private void ReturnEnemyToPool(IPoolable enemy)
        {
            if (enemy == null)
            {
                LogWarning("Attempted to return null enemy to pool!");
                return;
            }
            
            if (_enemyPrefabMap.TryGetValue(enemy, out var prefab))
            {
                _poolManager.ReturnToPool(prefab, enemy);
                _enemyPrefabMap.Remove(enemy);
            }
            else
            {
                LogWarning($"Enemy not found in prefab map. Cannot return to pool.");
            }
        }

        #endregion

        #region Initialization

        private bool ValidateSetup()
        {
            if (waveSettings == null)
            {
                Debug.LogError("[WaveManager] No LevelWaveSettings assigned!", this);
                enabled = false;
                return false;
            }

            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogError("[WaveManager] No spawn points assigned!", this);
                enabled = false;
                return false;
            }

            // Runtime validation
            if (!waveSettings.ValidateRuntime(spawnPoints.Length))
            {
                Debug.LogError("[WaveManager] Wave settings validation failed!", this);
                enabled = false;
                return false;
            }

            LogDebug($"WaveManager initialized: {waveSettings.Waves.Count} waves, {spawnPoints.Length} spawn points.");
            return true;
        }

        private void InitializePooling()
        {
            _poolParent = new GameObject("Enemy Pool").transform;
            _poolParent.SetParent(transform);
            _poolParent.localPosition = Vector3.zero;

            _poolManager = new EnemyPoolManager(_poolParent, poolDefaultCapacity, poolMaxSize);
        }

        private void PreWarmAllPools()
        {
            if (waveSettings == null || waveSettings.Waves == null) return;

            var prefabCounts = new Dictionary<GameObject, int>();

            // Count max concurrent enemies per prefab
            foreach (var wave in waveSettings.Waves)
            {
                // Null check for wave and spawn groups
                if (wave == null || wave.SpawnGroups == null) continue;
                
                foreach (var group in wave.SpawnGroups)
                {
                    // Null check for group and prefab
                    if (group == null || group.EnemyPrefab == null) continue;

                    if (!prefabCounts.ContainsKey(group.EnemyPrefab))
                    {
                        prefabCounts[group.EnemyPrefab] = 0;
                    }
                    prefabCounts[group.EnemyPrefab] += group.Count;
                }
            }

            // Pre-warm pools with FULL count needed (up to poolMaxSize)
            foreach (var kvp in prefabCounts)
            {
                // Warm the full amount needed, capped at poolMaxSize
                int warmCount = Mathf.Min(kvp.Value, poolMaxSize);
                
                // Warn if wave requires more enemies than pool can handle
                if (kvp.Value > poolMaxSize)
                {
                    Debug.LogWarning($"[WaveManager] Wave requires {kvp.Value} of '{kvp.Key.name}' but pool max is {poolMaxSize}! Increase poolMaxSize.");
                }
                else if (kvp.Value > poolDefaultCapacity)
                {
                    Debug.LogWarning($"[WaveManager] Wave requires {kvp.Value} of '{kvp.Key.name}' but default capacity is {poolDefaultCapacity}. Pool will auto-expand, but consider increasing poolDefaultCapacity.");
                }
                
                _poolManager.PreWarmPool(kvp.Key, warmCount);
                LogDebug($"Pre-warmed {warmCount} instances of '{kvp.Key.name}'");
            }

            LogDebug($"Pre-warmed {prefabCounts.Count} enemy pool(s).");
        }

        private void SubscribeToEvents()
        {
            OnEnemyDied += HandleEnemyDied;
        }

        private void UnsubscribeFromEvents()
        {
            OnEnemyDied -= HandleEnemyDied;
        }

        #endregion

        #region Validation

        private bool ValidateSpawnGroup(SpawnGroup group)
        {
            if (group.EnemyPrefab == null)
            {
                LogWarning("SpawnGroup has null enemy prefab!");
                return false;
            }

            if (group.SpawnPointIndex < 0 || group.SpawnPointIndex >= spawnPoints.Length)
            {
                LogWarning($"Invalid spawn point index: {group.SpawnPointIndex} (Max: {spawnPoints.Length - 1})");
                return false;
            }

            if (spawnPoints[group.SpawnPointIndex] == null)
            {
                LogWarning($"Spawn point at index {group.SpawnPointIndex} is null!");
                return false;
            }

            return true;
        }

        #endregion

        #region Debug Logging

        private void LogDebug(string message)
        {
            if (debugMode)
            {
                Debug.Log($"[WaveManager] {message}", this);
            }
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[WaveManager] {message}", this);
        }

        #endregion
    }
}
