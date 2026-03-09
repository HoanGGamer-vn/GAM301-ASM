using UnityEngine;
using UnityEngine.SceneManagement;
using Akila.FPSFramework; // For Damageable.OnAnyDamagableDied

namespace AkilaFPS
{
    /// <summary>
    /// Singleton quản lý trạng thái Win/Lose của level.
    /// 
    /// SETUP:
    /// 1. Tạo một Empty GameObject tên "LevelManager" trong Scene.
    /// 2. Gắn script này vào.
    /// 3. Kéo thả UI Panel Victory và GameOver vào 2 field tương ứng trong Inspector.
    /// 4. Đảm bảo cả 2 panel UI đều bị tắt (SetActive false) lúc ban đầu.
    /// 
    /// CÁCH HOẠT ĐỘNG:
    /// - Damageable.cs gọi LevelManager.Instance.TriggerGameOver() khi Player chết.
    /// - WaveManager.cs gọi LevelManager.Instance.NotifyAllWavesSpawned() khi spawn xong wave cuối,
    ///   và gọi LevelManager.Instance.NotifyAllEnemiesCleared() khi quái cuối chết.
    /// - Victory chỉ kích hoạt khi CẢ HAI điều kiện trên đều true.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        #region Singleton

        public static LevelManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[LevelManager] Duplicate instance detected. Destroying this one.");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            // Không DontDestroyOnLoad — mỗi scene có LevelManager riêng.

            // Subscribe to Damageable static event (cross-assembly safe)
            Damageable.OnAnyDamagableDied += HandleAnyDamagableDied;
        }

        private void OnDestroy()
        {
            // Unsubscribe to prevent memory leaks
            Damageable.OnAnyDamagableDied -= HandleAnyDamagableDied;

            if (Instance == this)
                Instance = null;
        }

        #endregion

        #region Inspector Fields

        [Header("=== UI References ===")]
        [Tooltip("Panel UI hiển thị khi thắng (Victory Screen). Phải tắt sẵn trong scene.")]
        [SerializeField] private GameObject victoryUI;

        [Tooltip("Panel UI hiển thị khi thua (Game Over Screen). Phải tắt sẵn trong scene.")]
        [SerializeField] private GameObject gameOverUI;

        [Header("=== Settings ===")]
        [Tooltip("Delay (giây realtime) trước khi hiện UI Victory. Cho phép animation cuối.")]
        [SerializeField] private float victoryDelay = 1.5f;

        [Tooltip("Delay (giây realtime) trước khi hiện UI Game Over.")]
        [SerializeField] private float gameOverDelay = 1.0f;

        [Tooltip("Nếu true, game sẽ đóng băng (timeScale=0) khi hiện UI kết quả.")]
        [SerializeField] private bool freezeTimeOnResult = true;

        #endregion

        #region State Tracking

        /// <summary>
        /// True nếu game đã kết thúc (thắng hoặc thua). Ngăn trigger trùng.
        /// </summary>
        private bool _isGameOver = false;

        /// <summary>
        /// True khi WaveManager báo đã spawn xong toàn bộ wave.
        /// </summary>
        private bool _allWavesSpawned = false;

        /// <summary>
        /// True khi WaveManager báo quái cuối cùng đã chết.
        /// </summary>
        private bool _allEnemiesCleared = false;

        /// <summary>
        /// Trạng thái game hiện tại, đọc từ bên ngoài nếu cần.
        /// </summary>
        public bool IsGameOver => _isGameOver;

        #endregion

        #region Public API — Gọi từ các script khác

        /// <summary>
        /// Handler nhận static event từ Damageable. Chỉ trigger Game Over nếu Player chết.
        /// </summary>
        private void HandleAnyDamagableDied(Damageable damageable)
        {
            if (damageable == null) return;
            if (damageable.type != DamagableType.Player) return; // Quái chết → bỏ qua

            TriggerGameOver();
        }

        /// <summary>
        /// Hiện Game Over UI và đóng băng game.
        /// </summary>
        public void TriggerGameOver()
        {
            if (_isGameOver) return; // Đã kết thúc rồi, không trigger lại.
            _isGameOver = true;

            Debug.Log("<color=red>[LevelManager] ===== GAME OVER ===== Player has died!</color>");
            StartCoroutine(ShowResultCoroutine(gameOverUI, gameOverDelay));
        }

        /// <summary>
        /// GỌI TỪ WaveManager.cs khi OnAllWavesCompleted fire.
        /// Đánh dấu đã spawn xong, sau đó kiểm tra Victory.
        /// </summary>
        public void NotifyAllWavesSpawned()
        {
            _allWavesSpawned = true;
            Debug.Log("<color=yellow>[LevelManager] All waves have finished spawning.</color>");
            CheckVictoryCondition();
        }

        /// <summary>
        /// GỌI TỪ WaveManager.cs khi OnAllEnemiesCleared fire (activeEnemies == 0).
        /// Đánh dấu quái đã chết hết, sau đó kiểm tra Victory.
        /// </summary>
        public void NotifyAllEnemiesCleared()
        {
            _allEnemiesCleared = true;
            Debug.Log("<color=yellow>[LevelManager] All enemies have been cleared.</color>");
            CheckVictoryCondition();
        }

        #endregion

        #region Victory Logic

        /// <summary>
        /// Kiểm tra cả 2 điều kiện: spawn xong + quái chết hết → Victory.
        /// </summary>
        private void CheckVictoryCondition()
        {
            if (_isGameOver) return; // Player đã chết trước → không thắng.

            if (_allWavesSpawned && _allEnemiesCleared)
            {
                _isGameOver = true;
                Debug.Log("<color=green>[LevelManager] ===== VICTORY ===== All waves cleared!</color>");
                StartCoroutine(ShowResultCoroutine(victoryUI, victoryDelay));
            }
        }

        #endregion

        #region Coroutine hiện UI

        /// <summary>
        /// Đợi delay (realtime, không bị ảnh hưởng bởi timeScale) rồi hiện UI và freeze game.
        /// </summary>
        private System.Collections.IEnumerator ShowResultCoroutine(GameObject uiPanel, float delay)
        {
            // Dùng WaitForSecondsRealtime để delay vẫn chạy khi timeScale = 0
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);

            // === Báo cho Framework biết game đã "paused" → ngừng capture input bắn/nhìn ===
            FPSFrameworkCore.IsPaused = true;

            // Bật UI panel
            if (uiPanel != null)
            {
                uiPanel.SetActive(true);

                // Đảm bảo CanvasGroup cho phép tương tác button
                var canvasGroup = uiPanel.GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                    canvasGroup = uiPanel.AddComponent<CanvasGroup>();

                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }
            else
            {
                Debug.LogWarning("[LevelManager] UI Panel is null! Assign it in the Inspector.");
            }

            // Tắt HUD gameplay (UIManager của Akila Framework)
            if (Akila.FPSFramework.UIManager.Instance != null)
            {
                Akila.FPSFramework.UIManager.Instance.gameObject.SetActive(false);
                Debug.Log("[LevelManager] HUD disabled.");
            }

            // Đóng băng game
            if (freezeTimeOnResult)
            {
                Time.timeScale = 0f;
                Debug.Log("[LevelManager] Time.timeScale set to 0 (game frozen).");
            }

            // Mở khoá cursor cho UI
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        #endregion

        #region UI Button Callbacks (gắn vào Button trong Inspector)

        /// <summary>
        /// Restart level hiện tại. Gắn vào Button "Retry" trên cả Victory và GameOver UI.
        /// </summary>
        public void RestartLevel()
        {
            Time.timeScale = 1f;
            FPSFrameworkCore.IsPaused = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// Về Main Menu. Gắn vào Button "Main Menu".
        /// Đổi "MainMenu" thành tên scene thật của bạn.
        /// </summary>
        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            FPSFrameworkCore.IsPaused = false;
            SceneManager.LoadScene("Main Menu"); // ← Đổi tên scene nếu cần
        }

        /// <summary>
        /// Thoát game (chỉ hoạt động trên build, không hoạt động trong Editor).
        /// </summary>
        public void QuitGame()
        {
            Time.timeScale = 1f;
            FPSFrameworkCore.IsPaused = false;
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }

        #endregion
    }
}
