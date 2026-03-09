using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Sirenix.OdinInspector;

namespace AkilaFPS.WaveSystem
{
    /// <summary>
    /// ScriptableObject containing all wave configurations for a single level with advanced features:
    /// - Difficulty Curve: AnimationCurve to scale enemy counts based on level progress
    /// - Enemy Budget System: Each enemy type has a cost, waves have budgets
    /// - Spawn Throttling: Max concurrent enemies and minimum spawn intervals
    /// - Pool Safety: Interface-based reset system for proper enemy pooling
    /// 
    /// Create via: Assets > Create > Akila FPS > Level Wave Settings
    /// </summary>
    [CreateAssetMenu(fileName = "Level_Waves", menuName = "Akila FPS/Level Wave Settings", order = 1)]
    public class LevelWaveSettings : ScriptableObject
    {
        #region Level Info
        
        [BoxGroup("Level Information")]
        [LabelText("Level Name")]
        [Tooltip("Display name for this level")]
        public string LevelName = "New Level";

        [BoxGroup("Level Information")]
        [TextArea(3, 6)]
        [Tooltip("Description and design notes for this level")]
        public string LevelDescription;

        [BoxGroup("Level Information")]
        [PreviewField(80, ObjectFieldAlignment.Center)]
        [Tooltip("Optional thumbnail for this level")]
        public Sprite LevelThumbnail;

        #endregion

        #region Difficulty Curve System

        [BoxGroup("Difficulty Curve")]
        [InfoBox("The difficulty curve controls how enemy counts scale throughout the level. " +
                 "X-axis = Wave Progress (0 to 1), Y-axis = Multiplier (0.5x to 3x)", InfoMessageType.Info)]
        [LabelText("Enable Difficulty Scaling")]
        [Tooltip("If enabled, enemy counts will be multiplied by the curve value based on wave progress")]
        public bool UseDifficultyCurve = true;

        [BoxGroup("Difficulty Curve")]
        [ShowIf("UseDifficultyCurve")]
        [Tooltip("Multiplier curve from wave 0 to final wave. Example: Start at 1.0, end at 2.5 for gradual scaling")]
        [LabelText("Count Multiplier Curve")]
        public AnimationCurve DifficultyCountCurve = AnimationCurve.Linear(0f, 1f, 1f, 2f);

        [BoxGroup("Difficulty Curve")]
        [ShowIf("UseDifficultyCurve")]
        [Tooltip("Budget multiplier curve from wave 0 to final wave")]
        [LabelText("Budget Multiplier Curve")]
        public AnimationCurve DifficultyBudgetCurve = AnimationCurve.Linear(0f, 1f, 1f, 2f);

        [BoxGroup("Difficulty Curve")]
        [ShowIf("UseDifficultyCurve")]
        [ReadOnly]
        [ShowInInspector]
        [LabelText("Preview")]
        [Tooltip("Shows how difficulty scales across waves")]
        private string DifficultyPreview
        {
            get
            {
                if (Waves == null || Waves.Count == 0) return "No waves configured";
                
                float startMult = GetDifficultyMultiplier(0);
                float midMult = GetDifficultyMultiplier(Waves.Count / 2);
                float endMult = GetDifficultyMultiplier(Waves.Count - 1);
                
                return $"Wave 1: {startMult:F2}x | Mid: {midMult:F2}x | Final: {endMult:F2}x";
            }
        }

        #endregion

        #region Spawn Throttling

        [BoxGroup("Spawn Throttling")]
        [InfoBox("Throttling prevents too many enemies from spawning simultaneously, which helps maintain performance.", 
                 InfoMessageType.Warning)]
        [LabelText("Enable Throttling")]
        [Tooltip("If enabled, spawn system will respect concurrent enemy limits and spawn intervals")]
        public bool UseSpawnThrottling = true;

        [BoxGroup("Spawn Throttling")]
        [ShowIf("UseSpawnThrottling")]
        [MinValue(5)]
        [Tooltip("Maximum number of enemies that can be active at the same time. Prevents FPS drops.")]
        [LabelText("Max Concurrent Enemies")]
        public int MaxConcurrentEnemies = 50;

        [BoxGroup("Spawn Throttling")]
        [ShowIf("UseSpawnThrottling")]
        [MinValue(0)]
        [Tooltip("Minimum time in seconds between spawn operations. Prevents frame spikes.")]
        [LabelText("Min Spawn Interval")]
        public float MinSpawnInterval = 0.1f;

        [BoxGroup("Spawn Throttling")]
        [ShowIf("UseSpawnThrottling")]
        [Tooltip("If true, spawns will queue and wait when limit is reached. If false, excess spawns are skipped.")]
        [LabelText("Queue When Full")]
        public bool QueueSpawnsWhenFull = true;

        [BoxGroup("Spawn Throttling")]
        [ShowIf("UseSpawnThrottling")]
        [MinValue(10)]
        [Tooltip("Maximum queued spawn requests before dropping new requests")]
        [LabelText("Max Queue Size")]
        public int MaxQueueSize = 100;

        #endregion

        #region Pool Configuration

        [BoxGroup("Pool Configuration")]
        [InfoBox("Configure object pooling for optimal performance. Pool size should be larger than MaxConcurrentEnemies.", 
                 InfoMessageType.Info)]
        [LabelText("Recommended Pool Size")]
        [ReadOnly]
        [ShowInInspector]
        private int RecommendedPoolSize => Mathf.CeilToInt(MaxConcurrentEnemies * 1.5f);

        [BoxGroup("Pool Configuration")]
        [Button(ButtonSizes.Large, Name = "Check Enemy Pool Safety")]
        [GUIColor(0.3f, 0.8f, 1f)]
        [PropertyOrder(5)]
        private void CheckPoolSafety()
        {
            if (Waves == null || Waves.Count == 0)
            {
                Debug.LogError($"[{name}] No waves configured!", this);
                return;
            }

            bool allSafe = true;
            HashSet<GameObject> checkedPrefabs = new HashSet<GameObject>();
            List<GameObject> missingInterface = new List<GameObject>();

            foreach (var wave in Waves)
            {
                if (wave == null || wave.SpawnGroups == null) continue;

                foreach (var group in wave.SpawnGroups)
                {
                    if (group == null || group.EnemyPrefab == null) continue;
                    if (checkedPrefabs.Contains(group.EnemyPrefab)) continue;

                    checkedPrefabs.Add(group.EnemyPrefab);

                    var poolableEnemy = group.EnemyPrefab.GetComponent<IPoolableEnemy>();
                    if (poolableEnemy == null)
                    {
                        missingInterface.Add(group.EnemyPrefab);
                        allSafe = false;
                    }
                }
            }

            if (allSafe)
            {
                Debug.Log($"<color=green>[{name}] ✓ All {checkedPrefabs.Count} enemy prefabs implement IPoolableEnemy!</color>", this);
            }
            else
            {
                Debug.LogWarning($"<color=yellow>[{name}] ⚠ {missingInterface.Count} enemy prefabs missing IPoolableEnemy interface:</color>", this);
                foreach (var prefab in missingInterface)
                {
                    Debug.LogWarning($"  - {prefab.name} (Cost will use ManualCost)", prefab);
                }
                Debug.LogWarning($"<color=yellow>Recommendation: Add IPoolableEnemy interface to these prefabs for proper pooling!</color>", this);
            }
        }

        #endregion

        #region Wave Configuration

        [Space(15)]
        [ListDrawerSettings(
            CustomAddFunction = "AddDefaultWave",
            DraggableItems = true,
            ShowFoldout = true,
            DefaultExpandedState = true,
            NumberOfItemsPerPage = 20
        )]
        [PropertyOrder(10)]
        public List<WaveData> Waves = new List<WaveData>();

        #endregion

        #region Statistics (Read-Only)

        [FoldoutGroup("Statistics", expanded: false)]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(100)]
        [LabelText("Total Waves")]
        private int TotalWaves => Waves?.Count ?? 0;

        [FoldoutGroup("Statistics")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(101)]
        [LabelText("Total Enemies (Base)")]
        private int TotalEnemiesBase
        {
            get
            {
                if (Waves == null) return 0;
                
                int total = 0;
                foreach (var wave in Waves)
                {
                    if (wave == null || wave.SpawnGroups == null) continue;
                    
                    foreach (var group in wave.SpawnGroups)
                    {
                        if (group != null)
                            total += group.Count;
                    }
                }
                return total;
            }
        }

        [FoldoutGroup("Statistics")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(102)]
        [LabelText("Total Enemies (Scaled)")]
        [ShowIf("UseDifficultyCurve")]
        private int TotalEnemiesScaled
        {
            get
            {
                if (Waves == null) return 0;
                
                int total = 0;
                for (int i = 0; i < Waves.Count; i++)
                {
                    var wave = Waves[i];
                    if (wave == null || wave.SpawnGroups == null) continue;
                    
                    float multiplier = GetDifficultyMultiplier(i);
                    foreach (var group in wave.SpawnGroups)
                    {
                        if (group != null)
                            total += Mathf.CeilToInt(group.Count * multiplier);
                    }
                }
                return total;
            }
        }

        [FoldoutGroup("Statistics")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(103)]
        [LabelText("Total Budget (All Waves)")]
        private int TotalBudgetAllWaves
        {
            get
            {
                if (Waves == null) return 0;
                int total = 0;
                foreach (var wave in Waves)
                {
                    if (wave != null && wave.UseBudgetSystem)
                        total += wave.TotalBudget;
                }
                return total;
            }
        }

        [FoldoutGroup("Statistics")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(104)]
        [LabelText("Est. Total Duration (seconds)")]
        private float EstimatedTotalDuration
        {
            get
            {
                if (Waves == null || Waves.Count == 0) return 0f;
                
                float total = 0f;
                foreach (var wave in Waves)
                {
                    if (wave == null) continue;
                    
                    total += wave.DelayBeforeWaveStart;
                    
                    if (wave.SpawnGroups != null && wave.SpawnGroups.Count > 0)
                    {
                        float maxDuration = 0f;
                        foreach (var group in wave.SpawnGroups)
                        {
                            if (group != null)
                            {
                                float duration = group.Count * group.SpawnDelay;
                                if (duration > maxDuration)
                                    maxDuration = duration;
                            }
                        }
                        total += maxDuration;
                    }
                }
                return total;
            }
        }

        [FoldoutGroup("Statistics")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(105)]
        [LabelText("Unique Enemy Types")]
        private int UniqueEnemyTypes
        {
            get
            {
                if (Waves == null) return 0;
                var uniquePrefabs = new HashSet<GameObject>();
                foreach (var wave in Waves)
                {
                    if (wave == null || wave.SpawnGroups == null) continue;
                    
                    foreach (var group in wave.SpawnGroups)
                    {
                        if (group != null && group.EnemyPrefab != null)
                            uniquePrefabs.Add(group.EnemyPrefab);
                    }
                }
                return uniquePrefabs.Count;
            }
        }

        [FoldoutGroup("Statistics")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(106)]
        [LabelText("Peak Concurrent Enemies")]
        [InfoBox("Estimated max enemies alive at once. Should be < MaxConcurrentEnemies", InfoMessageType.None)]
        private int PeakConcurrentEnemies
        {
            get
            {
                if (Waves == null) return 0;
                
                int maxPeak = 0;
                for (int i = 0; i < Waves.Count; i++)
                {
                    var wave = Waves[i];
                    if (wave == null || wave.SpawnGroups == null) continue;
                    
                    int wavePeak = 0;
                    float multiplier = UseDifficultyCurve ? GetDifficultyMultiplier(i) : 1f;
                    
                    foreach (var group in wave.SpawnGroups)
                    {
                        if (group != null)
                            wavePeak += Mathf.CeilToInt(group.Count * multiplier);
                    }
                    
                    if (wavePeak > maxPeak)
                        maxPeak = wavePeak;
                }
                
                return maxPeak;
            }
        }

        #endregion

        #region Validation

        [FoldoutGroup("Validation", expanded: false)]
        [Button(ButtonSizes.Large, Name = "Validate All Waves")]
        [PropertyOrder(200)]
        [GUIColor(0.3f, 0.8f, 1f)]
        private void ValidateWaveSettings()
        {
            if (Waves == null || Waves.Count == 0)
            {
                Debug.LogError($"[{name}] No waves configured!", this);
                return;
            }

            bool isValid = true;
            for (int i = 0; i < Waves.Count; i++)
            {
                var wave = Waves[i];
                if (wave == null)
                {
                    Debug.LogError($"[{name}] Wave {i} is null!", this);
                    isValid = false;
                    continue;
                }

                if (!wave.IsValid(int.MaxValue))
                {
                    Debug.LogError($"[{name}] Wave {i} '{wave.WaveName}' is invalid!", this);
                    isValid = false;
                }

                if (wave.SpawnGroups == null || wave.SpawnGroups.Count == 0)
                {
                    Debug.LogWarning($"[{name}] Wave {i} '{wave.WaveName}' has no spawn groups!", this);
                }
            }

            // Check throttling limits
            if (UseSpawnThrottling && PeakConcurrentEnemies > MaxConcurrentEnemies)
            {
                Debug.LogWarning($"[{name}] Peak concurrent enemies ({PeakConcurrentEnemies}) exceeds limit ({MaxConcurrentEnemies})! " +
                                $"Consider increasing MaxConcurrentEnemies or reducing wave sizes.", this);
            }

            if (isValid)
            {
                Debug.Log($"<color=green>[{name}] ✓ All {Waves.Count} waves are valid! " +
                         $"Total enemies: {(UseDifficultyCurve ? TotalEnemiesScaled : TotalEnemiesBase)}</color>", this);
            }
        }

        [FoldoutGroup("Validation")]
        [Button(ButtonSizes.Medium, Name = "Clear All Waves")]
        [PropertyOrder(201)]
        [GUIColor(1f, 0.3f, 0.3f)]
        private void ClearAllWaves()
        {
            if (Waves != null)
            {
                Waves.Clear();
                Debug.Log($"[{name}] All waves cleared.", this);
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Custom add function for Odin Inspector to create waves with sensible defaults.
        /// </summary>
        private WaveData AddDefaultWave()
        {
            int waveIndex = Waves.Count;
            float progress = Waves.Count > 0 ? (float)waveIndex / 10f : 0f; // Assume ~10 waves
            int suggestedBudget = Mathf.CeilToInt(500f * (1f + progress));

            return new WaveData
            {
                WaveName = $"Wave {Waves.Count + 1}",
                DelayBeforeWaveStart = 3f,
                UseBudgetSystem = false,
                TotalBudget = suggestedBudget,
                SpawnGroups = new List<SpawnGroup>()
            };
        }

        /// <summary>
        /// Gets the difficulty multiplier for a specific wave index based on the curve.
        /// </summary>
        /// <param name="waveIndex">Index of the wave (0-based)</param>
        /// <returns>Multiplier value from the difficulty curve</returns>
        public float GetDifficultyMultiplier(int waveIndex)
        {
            if (!UseDifficultyCurve || Waves == null || Waves.Count <= 1)
                return 1f;

            float progress = (float)waveIndex / (Waves.Count - 1);
            return DifficultyCountCurve.Evaluate(progress);
        }

        /// <summary>
        /// Gets the budget multiplier for a specific wave index based on the curve.
        /// </summary>
        public float GetBudgetMultiplier(int waveIndex)
        {
            if (!UseDifficultyCurve || Waves == null || Waves.Count <= 1)
                return 1f;

            float progress = (float)waveIndex / (Waves.Count - 1);
            return DifficultyBudgetCurve.Evaluate(progress);
        }

        /// <summary>
        /// Calculates the actual spawn count for a group considering difficulty scaling.
        /// </summary>
        public int GetScaledSpawnCount(int waveIndex, int baseCount)
        {
            float multiplier = GetDifficultyMultiplier(waveIndex);
            return Mathf.CeilToInt(baseCount * multiplier);
        }

        /// <summary>
        /// Calculates the actual budget for a wave considering difficulty scaling.
        /// </summary>
        public int GetScaledBudget(int waveIndex, int baseBudget)
        {
            float multiplier = GetBudgetMultiplier(waveIndex);
            return Mathf.CeilToInt(baseBudget * multiplier);
        }

        /// <summary>
        /// Validates all waves against actual spawn point count (called at runtime by WaveManager).
        /// </summary>
        /// <param name="spawnPointCount">Number of spawn points available</param>
        /// <returns>True if all waves are valid</returns>
        public bool ValidateRuntime(int spawnPointCount)
        {
            if (Waves == null || Waves.Count == 0)
            {
                Debug.LogError($"[{name}] No waves configured!", this);
                return false;
            }

            int maxIndex = spawnPointCount - 1;
            bool isValid = true;

            for (int i = 0; i < Waves.Count; i++)
            {
                if (Waves[i] == null || !Waves[i].IsValid(maxIndex))
                {
                    Debug.LogError($"[{name}] Wave {i} is invalid! Check spawn point indices.", this);
                    isValid = false;
                }
            }

            return isValid;
        }

        /// <summary>
        /// Gets a specific wave by index.
        /// </summary>
        public WaveData GetWave(int index)
        {
            if (Waves == null || index < 0 || index >= Waves.Count)
                return null;
            return Waves[index];
        }

        #endregion
    }
}
