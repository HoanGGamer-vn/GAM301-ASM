using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Sirenix.OdinInspector;

namespace AkilaFPS.WaveSystem
{
    /// <summary>
    /// Represents a single wave containing multiple spawn groups with budget system.
    /// Each wave can spawn different enemy types at different spawn points with custom timing.
    /// Budget system ensures balanced difficulty scaling.
    /// </summary>
    [Serializable]
    public class WaveData
    {
        [FoldoutGroup("Wave Info")]
        [LabelText("Wave Name")]
        [Tooltip("Display name for this wave (e.g., 'Easy Start', 'Boss Rush')")]
        public string WaveName = "Wave";

        [FoldoutGroup("Wave Info")]
        [TextArea(2, 4)]
        [Tooltip("Optional description for designers")]
        public string Description;

        [FoldoutGroup("Wave Info")]
        [MinValue(0)]
        [Tooltip("Delay in seconds before this wave starts (after previous wave completes)")]
        public float DelayBeforeWaveStart = 3f;

        [Space(5)]
        [BoxGroup("Budget System")]
        [LabelText("Use Budget System")]
        [Tooltip("If enabled, wave will limit spawns based on TotalBudget. Otherwise spawns all groups as configured.")]
        public bool UseBudgetSystem = false;

        [BoxGroup("Budget System")]
        [ShowIf("UseBudgetSystem")]
        [MinValue(0)]
        [Tooltip("Total budget points for this wave. System will spawn enemies until budget is exhausted.")]
        [LabelText("Total Budget")]
        public int TotalBudget = 500;

        [BoxGroup("Budget System")]
        [ShowIf("UseBudgetSystem")]
        [Tooltip("If enabled, budget overrides individual spawn group counts")]
        [LabelText("Budget Overrides Count")]
        public bool BudgetOverridesCount = true;

        [Space(10)]
        [TableList(ShowIndexLabels = true, AlwaysExpanded = true)]
        [Tooltip("All spawn groups in this wave. Groups can spawn simultaneously or sequentially.")]
        [ListDrawerSettings(
            CustomAddFunction = "AddDefaultSpawnGroup",
            DraggableItems = true,
            ShowFoldout = false,
            NumberOfItemsPerPage = 10
        )]
        public List<SpawnGroup> SpawnGroups = new List<SpawnGroup>();

        [FoldoutGroup("Wave Info")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(100)]
        [LabelText("Total Enemies")]
        private int TotalEnemyCount
        {
            get
            {
                if (SpawnGroups == null || SpawnGroups.Count == 0) return 0;
                
                int total = 0;
                foreach (var group in SpawnGroups)
                {
                    if (group != null)
                        total += group.Count;
                }
                return total;
            }
        }

        [FoldoutGroup("Wave Info")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(101)]
        [LabelText("Total Budget Cost")]
        [ShowIf("UseBudgetSystem")]
        private int TotalBudgetCost
        {
            get
            {
                if (SpawnGroups == null || SpawnGroups.Count == 0) return 0;
                
                int total = 0;
                foreach (var group in SpawnGroups)
                {
                    if (group != null)
                        total += group.GetTotalCost();
                }
                return total;
            }
        }

        [FoldoutGroup("Wave Info")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(102)]
        [LabelText("Budget Status")]
        [ShowIf("UseBudgetSystem")]
        private string BudgetStatus
        {
            get
            {
                if (!UseBudgetSystem) return "Budget Disabled";
                
                int cost = TotalBudgetCost;
                if (cost <= TotalBudget)
                    return $"✓ Under Budget ({cost}/{TotalBudget})";
                else
                    return $"⚠ Over Budget! ({cost}/{TotalBudget})";
            }
        }

        [FoldoutGroup("Wave Info")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(103)]
        [LabelText("Estimated Duration")]
        private float EstimatedDuration
        {
            get
            {
                if (SpawnGroups == null || SpawnGroups.Count == 0) return 0f;
                
                float maxDuration = 0f;
                foreach (var group in SpawnGroups)
                {
                    if (group != null)
                    {
                        float duration = group.Count * group.SpawnDelay;
                        if (duration > maxDuration)
                            maxDuration = duration;
                    }
                }
                
                return maxDuration + DelayBeforeWaveStart;
            }
        }

        /// <summary>
        /// Custom add function for Odin Inspector to create spawn groups with sensible defaults.
        /// </summary>
        private SpawnGroup AddDefaultSpawnGroup()
        {
            return new SpawnGroup
            {
                Count = 5,
                SpawnDelay = 1f,
                SpawnPointIndex = 0,
                DifficultyMultiplier = 1f,
                ManualCost = 10
            };
        }

        /// <summary>
        /// Calculates the actual spawn count for each group based on budget constraints.
        /// </summary>
        public List<int> CalculateAffordableSpawnCounts()
        {
            var counts = new List<int>();
            
            if (!UseBudgetSystem || !BudgetOverridesCount)
            {
                // Return original counts
                foreach (var group in SpawnGroups)
                {
                    counts.Add(group != null ? group.Count : 0);
                }
                return counts;
            }

            int remainingBudget = TotalBudget;

            foreach (var group in SpawnGroups)
            {
                if (group == null)
                {
                    counts.Add(0);
                    continue;
                }

                int affordableCount = group.CalculateAffordableCount(remainingBudget);
                counts.Add(affordableCount);
                remainingBudget -= affordableCount * group.GetEnemyCost();
            }

            return counts;
        }

        /// <summary>
        /// Validates that the wave data is configured correctly.
        /// </summary>
        /// <param name="maxSpawnPointIndex">Maximum valid spawn point index</param>
        /// <returns>True if wave is valid</returns>
        public bool IsValid(int maxSpawnPointIndex)
        {
            if (SpawnGroups == null || SpawnGroups.Count == 0)
            {
                Debug.LogWarning($"Wave '{WaveName}' has no spawn groups!");
                return false;
            }

            foreach (var group in SpawnGroups)
            {
                if (group == null)
                {
                    Debug.LogWarning($"Wave '{WaveName}' contains null spawn group!");
                    return false;
                }
                
                if (!group.IsValid(maxSpawnPointIndex))
                {
                    Debug.LogWarning($"Wave '{WaveName}' contains invalid spawn group!");
                    return false;
                }
            }

            // Warn if budget is exceeded
            if (UseBudgetSystem && TotalBudgetCost > TotalBudget)
            {
                Debug.LogWarning($"Wave '{WaveName}' total cost ({TotalBudgetCost}) exceeds budget ({TotalBudget})!");
            }

            return true;
        }
    }
}
