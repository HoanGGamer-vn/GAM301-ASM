using System;
using UnityEngine;
using Sirenix.OdinInspector;

namespace AkilaFPS.WaveSystem
{
    /// <summary>
    /// Represents a single group of enemies to spawn within a wave.
    /// Defines what enemy to spawn, how many, the delay between each spawn, and which spawn point to use.
    /// Now includes budget system for dynamic spawn calculation.
    /// </summary>
    [Serializable]
    public class SpawnGroup
    {
        [HorizontalGroup("Main", Width = 0.35f)]
        [AssetsOnly]
        [Required("Enemy prefab is required")]
        [PreviewField(55, ObjectFieldAlignment.Left)]
        [Tooltip("The enemy prefab to spawn. Must have a component implementing IPoolableEnemy.")]
        public GameObject EnemyPrefab;

        [HorizontalGroup("Main")]
        [VerticalGroup("Main/Settings")]
        [MinValue(1)]
        [Tooltip("Number of enemies to spawn in this group (can be scaled by difficulty curve)")]
        public int Count = 5;

        [VerticalGroup("Main/Settings")]
        [MinValue(0)]
        [Tooltip("Delay in seconds between spawning each enemy in this group")]
        public float SpawnDelay = 0.5f;

        [VerticalGroup("Main/Settings")]
        [MinValue(0)]
        [Tooltip("Index of the spawn point to use. Must match an index in the WaveManager's spawn points array.")]
        public int SpawnPointIndex = 0;

        [VerticalGroup("Main/Settings")]
        [ProgressBar(0, 3, ColorGetter = "GetHealthColor")]
        [Tooltip("Additional difficulty multiplier for this spawn group (affects health/damage)")]
        [Range(1f, 3f)]
        public float DifficultyMultiplier = 1f;

        [Space(5)]
        [HorizontalGroup("Main")]
        [VerticalGroup("Main/Budget")]
        [LabelText("Enemy Cost")]
        [MinValue(1)]
        [Tooltip("Budget cost per enemy. If EnemyPrefab has IPoolableEnemy, this is auto-calculated. Otherwise uses this value.")]
        [InfoBox("Cost is calculated from IPoolableEnemy interface if available", InfoMessageType.None)]
        public int ManualCost = 10;

        [VerticalGroup("Main/Budget")]
        [ReadOnly]
        [ShowInInspector]
        [LabelText("Total Cost")]
        [Tooltip("Total budget cost for this spawn group (Count × Cost)")]
        private int TotalCost => Count * GetEnemyCost();

        [VerticalGroup("Main/Budget")]
        [ReadOnly]
        [ShowInInspector]
        [LabelText("Has Interface")]
        [Tooltip("Whether this enemy implements IPoolableEnemy")]
        private bool HasPoolInterface => EnemyPrefab != null && EnemyPrefab.GetComponent<IPoolableEnemy>() != null;

        private Color GetHealthColor(float value)
        {
            if (value <= 1.2f) return Color.green;
            if (value <= 2f) return Color.yellow;
            return Color.red;
        }

        /// <summary>
        /// Gets the cost of a single enemy in this group.
        /// Prioritizes IPoolableEnemy interface, falls back to ManualCost.
        /// </summary>
        public int GetEnemyCost()
        {
            if (EnemyPrefab == null) return ManualCost;

            var poolableEnemy = EnemyPrefab.GetComponent<IPoolableEnemy>();
            return poolableEnemy != null ? poolableEnemy.Cost : ManualCost;
        }

        /// <summary>
        /// Gets the total budget cost for this spawn group.
        /// </summary>
        public int GetTotalCost()
        {
            return Count * GetEnemyCost();
        }

        /// <summary>
        /// Calculates how many enemies can be spawned with the given budget.
        /// </summary>
        public int CalculateAffordableCount(int availableBudget)
        {
            int cost = GetEnemyCost();
            if (cost <= 0) return 0;
            return Mathf.Min(Count, availableBudget / cost);
        }

        /// <summary>
        /// Validates that the spawn group has all required data configured correctly.
        /// </summary>
        public bool IsValid(int maxSpawnPointIndex)
        {
            if (EnemyPrefab == null) return false;
            if (Count <= 0) return false;
            if (SpawnPointIndex < 0 || SpawnPointIndex > maxSpawnPointIndex) return false;
            if (GetEnemyCost() <= 0) return false;
            return true;
        }
    }
}
