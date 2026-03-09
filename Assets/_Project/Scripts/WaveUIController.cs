using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AkilaFPS.WaveSystem;

namespace AkilaFPS
{
    /// <summary>
    /// Example: Connects WaveManager events to UI
    /// Attach this to a UI manager GameObject
    /// </summary>
    public class WaveUIController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WaveManager waveManager;

        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private TextMeshProUGUI enemyCountText;
        [SerializeField] private GameObject victoryPanel;

        private void Start()
        {
            if (waveManager == null)
            {
                waveManager = FindFirstObjectByType<WaveManager>();
            }

            // Subscribe to events
            if (waveManager != null)
            {
                waveManager.OnWaveStarted += HandleWaveStarted;
                waveManager.OnWaveEnded += HandleWaveEnded;
                waveManager.OnAllWavesCompleted += HandleAllWavesCompleted;
                waveManager.OnEnemySpawned += HandleEnemySpawned;
                waveManager.OnAllEnemiesCleared += HandleAllEnemiesCleared;
            }

            if (victoryPanel != null)
                victoryPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            // Unsubscribe to prevent memory leaks
            if (waveManager != null)
            {
                waveManager.OnWaveStarted -= HandleWaveStarted;
                waveManager.OnWaveEnded -= HandleWaveEnded;
                waveManager.OnAllWavesCompleted -= HandleAllWavesCompleted;
                waveManager.OnEnemySpawned -= HandleEnemySpawned;
                waveManager.OnAllEnemiesCleared -= HandleAllEnemiesCleared;
            }
        }

        #region Event Handlers

        private void HandleWaveStarted(int waveIndex, WaveData waveData)
        {
            Debug.Log($"<color=cyan>Wave {waveIndex + 1} Started: {waveData.WaveName}</color>");

            if (waveText != null)
            {
                waveText.text = $"Wave {waveIndex + 1}: {waveData.WaveName}";
            }

            // Play wave start sound
            // AudioManager.Instance?.PlaySound("WaveStart");
        }

        private void HandleWaveEnded(int waveIndex)
        {
            Debug.Log($"<color=yellow>Wave {waveIndex + 1} Spawning Complete</color>");
        }

        private void HandleAllWavesCompleted()
        {
            Debug.Log("<color=green>ALL WAVES COMPLETED! VICTORY!</color>");

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }

            // Show victory screen
            // UIManager.Instance?.ShowVictory();
        }

        private void HandleEnemySpawned(IPoolable enemy, int waveIndex, Vector3 position)
        {
            // Update enemy counter
            UpdateEnemyCount();

            // Play spawn effect
            // Instantiate(spawnEffect, position, Quaternion.identity);
        }

        private void HandleAllEnemiesCleared(int waveIndex)
        {
            Debug.Log($"<color=lime>All enemies in Wave {waveIndex + 1} cleared!</color>");

            // Give rewards
            // PlayerInventory.Instance?.AddGold(100 * (waveIndex + 1));
        }

        #endregion

        #region UI Updates

        private void UpdateEnemyCount()
        {
            if (enemyCountText != null && waveManager != null)
            {
                // Use reflection or add public property to WaveManager
                // For now, just placeholder
                enemyCountText.text = $"Enemies Active";
            }
        }

        #endregion

        #region Public Methods (for UI Buttons)

        public void StartWavesButton()
        {
            waveManager?.StartWaves();
        }

        public void StopWavesButton()
        {
            waveManager?.StopWaves();
        }

        public void ClearAllEnemiesButton()
        {
            waveManager?.ClearAllEnemies();
        }

        #endregion
    }
}
