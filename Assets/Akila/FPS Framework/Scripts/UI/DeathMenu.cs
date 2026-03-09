using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Akila.FPSFramework;

namespace Akila.FPSFramework.UI
{
    [AddComponentMenu("Akila/FPS Framework/UI/Death Menu")]
    [RequireComponent(typeof(CanvasGroup))]
    public class DeathMenu : Menu
    {
        [Header("Death Menu Settings")]
        [Tooltip("Automatically find the player's Damageable component")]
        public bool autoFindPlayer = true;

        [Tooltip("Reference to the player's Damageable component (set manually if autoFindPlayer is false)")]
        public Damageable playerDamageable;

        [Space]
        [Tooltip("Work independently without MenusManager (recommended)")]
        public bool standaloneMode = true;

        [Tooltip("Delay before showing the death menu (in seconds)")]
        public float showDelay = 1f;

        [Tooltip("Whether to show the cursor when the death menu is displayed")]
        public bool showCursor = true;

        [Tooltip("Whether to pause the game when the death menu is shown")]
        public bool pauseOnDeath = false;

        [Tooltip("Time scale to use when paused (usually 0)")]
        [Range(0f, 1f)]
        public float pausedTimeScale = 0f;

        private CanvasGroup canvasGroup;

        private float previousTimeScale = 1f;
        private bool isWaitingToShow = false;
        private bool hasSubscribed = false;
        private float retryFindPlayerTime = 0f;
        private const float RETRY_INTERVAL = 1f;

        protected override void Start()
        {
            base.Start();

            Debug.Log("<color=cyan>[DeathMenu] Start() called, initializing...</color>", this);

            // Get CanvasGroup component
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                Debug.LogError("[DeathMenu] CanvasGroup component is required! Adding one automatically.", this);
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // Make sure the menu starts closed
            if (standaloneMode)
            {
                HideInstant();
            }
            else
            {
                CloseMenu();
            }

            // Try to find and subscribe to player
            TrySubscribeToPlayer();
        }

        private void OnDestroy()
        {
            // Unsubscribe from the death event when destroyed
            if (playerDamageable != null)
            {
                playerDamageable.onDeath.RemoveListener(OnPlayerDeath);
            }
        }

        protected override void Update()
        {
            if (!standaloneMode)
            {
                base.Update();
            }

            // Try to find and subscribe to player if not yet done
            if (!hasSubscribed && autoFindPlayer)
            {
                retryFindPlayerTime += Time.unscaledDeltaTime;
                if (retryFindPlayerTime >= RETRY_INTERVAL)
                {
                    retryFindPlayerTime = 0f;
                    TrySubscribeToPlayer();
                }
            }

            // Handle cursor visibility
            if (standaloneMode)
            {
                bool isVisible = canvasGroup != null && canvasGroup.alpha > 0.01f && canvasGroup.gameObject.activeInHierarchy;
                
                if (isVisible && showCursor)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
            else if (IsOpen && showCursor)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        /// <summary>
        /// Attempts to find player and subscribe to death event
        /// </summary>
        private void TrySubscribeToPlayer()
        {
            if (playerDamageable == null)
            {
                FindPlayerDamageable();
            }

            if (playerDamageable != null && !hasSubscribed)
            {
                playerDamageable.onDeath.AddListener(OnPlayerDeath);
                hasSubscribed = true;
                Debug.Log($"<color=green>[DeathMenu] Successfully subscribed to {playerDamageable.gameObject.name} death event</color>", this);
            }
        }

        /// <summary>
        /// Finds the player's Damageable component in the scene
        /// </summary>
        private void FindPlayerDamageable()
        {
            Debug.Log("<color=yellow>[DeathMenu] Searching for player Damageable...</color>", this);

            // Try to find a Damageable with Player type
            Damageable[] allDamageables = FindObjectsByType<Damageable>(FindObjectsSortMode.None);
            
            Debug.Log($"<color=yellow>[DeathMenu] Found {allDamageables.Length} Damageable components in scene</color>", this);

            foreach (Damageable damageable in allDamageables)
            {
                Debug.Log($"<color=yellow>[DeathMenu] Checking {damageable.gameObject.name} - Type: {damageable.type}</color>", damageable);

                if (damageable.type == DamagableType.Player)
                {
                    playerDamageable = damageable;
                    Debug.Log($"<color=green>[DeathMenu] ✓ Found player Damageable on {damageable.gameObject.name}!</color>", this);
                    return;
                }
            }

            Debug.LogWarning("<color=red>[DeathMenu] ✗ Could not find a Damageable with type set to Player!</color>", this);
        }

        /// <summary>
        /// Called when the player dies
        /// </summary>
        private void OnPlayerDeath()
        {
            Debug.Log($"<color=red>[DeathMenu] ★★★ OnPlayerDeath() CALLED! ★★★</color>", this);
            Debug.Log($"<color=yellow>[DeathMenu] Showing death menu after {showDelay}s delay...</color>", this);

            // Hide damage/heal effects immediately
            if (DamageableEffectsVisualizer.instance != null)
            {
                DamageableEffectsVisualizer.instance.HideEffects();
            }

            // Disable player controls
            DisablePlayerControls();

            if (!isWaitingToShow)
            {
                StartCoroutine(ShowDeathMenuWithDelay());
            }
            else
            {
                Debug.LogWarning("[DeathMenu] Already waiting to show menu, skipping...", this);
            }
        }

        /// <summary>
        /// Disables player controls to prevent movement while dead
        /// </summary>
        private void DisablePlayerControls()
        {
            if (playerDamageable == null) return;

            // Disable character controller if exists
            var characterController = playerDamageable.GetComponent<CharacterController>();
            if (characterController != null)
            {
                characterController.enabled = false;
            }

            // Disable ICharacterController (framework's interface)
            var iCharController = playerDamageable.GetComponent<ICharacterController>();
            if (iCharController != null)
            {
                MonoBehaviour controllerBehaviour = iCharController as MonoBehaviour;
                if (controllerBehaviour != null)
                {
                    controllerBehaviour.enabled = false;
                }
            }

            Debug.Log("<color=yellow>[DeathMenu] Player controls disabled</color>", this);
        }

        /// <summary>
        /// Enables player controls after respawn
        /// </summary>
        private void EnablePlayerControls()
        {
            if (playerDamageable == null) return;

            // Enable character controller if exists
            var characterController = playerDamageable.GetComponent<CharacterController>();
            if (characterController != null)
            {
                characterController.enabled = true;
            }

            // Enable ICharacterController (framework's interface)
            var iCharController = playerDamageable.GetComponent<ICharacterController>();
            if (iCharController != null)
            {
                MonoBehaviour controllerBehaviour = iCharController as MonoBehaviour;
                if (controllerBehaviour != null)
                {
                    controllerBehaviour.enabled = true;
                }
            }

            Debug.Log("<color=cyan>[DeathMenu] Player controls enabled</color>", this);
        }

        /// <summary>
        /// Shows the death menu after a delay
        /// </summary>
        private IEnumerator ShowDeathMenuWithDelay()
        {
            isWaitingToShow = true;
            Debug.Log($"<color=cyan>[DeathMenu] Waiting {showDelay} seconds before showing menu...</color>", this);

            yield return new WaitForSecondsRealtime(showDelay);

            Debug.Log("<color=cyan>[DeathMenu] Delay complete, showing menu now!</color>", this);
            ShowDeathMenu();

            isWaitingToShow = false;
        }

        /// <summary>
        /// Shows the death menu
        /// </summary>
        public void ShowDeathMenu()
        {
            Debug.Log("<color=green>[DeathMenu] ★★★ ShowDeathMenu() CALLED! ★★★</color>", this);

            if (standaloneMode)
            {
                Debug.Log($"<color=green>[DeathMenu] Standalone mode - showing directly</color>", this);
                ShowInstant();
            }
            else
            {
                Debug.Log($"<color=green>[DeathMenu] MenuManager mode - IsOpen before: {IsOpen}</color>", this);
                OpenMenu();
                Debug.Log($"<color=green>[DeathMenu] OpenMenu() completed. IsOpen after: {IsOpen}</color>", this);
            }

            if (showCursor)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Debug.Log("<color=green>[DeathMenu] Cursor enabled</color>", this);
            }

            if (pauseOnDeath)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = pausedTimeScale;
                Debug.Log($"<color=green>[DeathMenu] Game paused (timescale: {pausedTimeScale})</color>", this);
            }

            Debug.Log("<color=green>[DeathMenu] Death menu fully opened!</color>", this);
        }

        /// <summary>
        /// Hides the death menu
        /// </summary>
        public void HideDeathMenu()
        {
            if (standaloneMode)
            {
                HideInstant();
            }
            else
            {
                CloseMenu();
            }

            if (pauseOnDeath)
            {
                Time.timeScale = previousTimeScale;
            }

            Debug.Log("<color=yellow>[DeathMenu] Death menu closed</color>", this);
        }

        /// <summary>
        /// Instantly shows the menu (standalone mode)
        /// </summary>
        private void ShowInstant()
        {
            if (canvasGroup != null)
            {
                gameObject.SetActive(true);
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
                Debug.Log("<color=green>[DeathMenu] Menu shown instantly (alpha=1)</color>", this);
            }
        }

        /// <summary>
        /// Instantly hides the menu (standalone mode)
        /// </summary>
        private void HideInstant()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                Debug.Log("<color=yellow>[DeathMenu] Menu hidden instantly (alpha=0)</color>", this);
            }
        }

        /// <summary>
        /// Respawns the player and closes the death menu
        /// </summary>
        public void Respawn()
        {
            Debug.Log("<color=cyan>[DeathMenu] Respawn requested</color>", this);

            if (playerDamageable != null && playerDamageable.allowRespawn)
            {
                // Reset death state (health, died flag, DeadConfirmed)
                playerDamageable.ResetDeathState();

                // Trigger respawn logic through the Actor
                if (playerDamageable.Actor != null)
                {
                    float delay = SpawnManager.Instance != null ? SpawnManager.Instance.respawnDelay : 0f;
                    playerDamageable.Actor.Respawn(delay);
                    
                    // Also invoke the respawn event
                    playerDamageable.onRespawn?.Invoke();
                }

                // Disable death camera if active
                if (DeathCamera.Instance != null && DeathCamera.Instance.isActiveAndEnabled)
                {
                    DeathCamera.Instance.Disable();
                }

                // Re-enable player controls
                EnablePlayerControls();

                // Hide the cursor
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;

                // Close the menu
                HideDeathMenu();
            }
            else
            {
                Debug.LogWarning("[DeathMenu] Cannot respawn: playerDamageable is null or respawn is not allowed.", this);
            }
        }

        /// <summary>
        /// Loads a scene (typically the main menu)
        /// </summary>
        public void LoadScene(string sceneName)
        {
            StartCoroutine(LoadSceneCoroutine(sceneName));
        }

        private IEnumerator LoadSceneCoroutine(string sceneName)
        {
            // Reset time scale before loading
            if (pauseOnDeath)
            {
                Time.timeScale = previousTimeScale;
            }

            yield return new WaitForFixedUpdate();

            LoadingScreen.LoadScene(sceneName);
        }

        /// <summary>
        /// Restarts the current scene
        /// </summary>
        public void RestartLevel()
        {
            StartCoroutine(RestartLevelCoroutine());
        }

        private IEnumerator RestartLevelCoroutine()
        {
            // Reset time scale before restarting
            if (pauseOnDeath)
            {
                Time.timeScale = previousTimeScale;
            }

            yield return new WaitForFixedUpdate();

            // Get the current scene name and reload it
            string currentSceneName = SceneManager.GetActiveScene().name;
            LoadingScreen.LoadScene(currentSceneName);
        }

        [ContextMenu("Test/Show Death Menu")]
        private void TestShowDeathMenu()
        {
            Debug.Log("<color=magenta>[DeathMenu TEST] Manually showing death menu...</color>", this);
            ShowDeathMenu();
        }

        [ContextMenu("Test/Find Player")]
        private void TestFindPlayer()
        {
            Debug.Log("<color=magenta>[DeathMenu TEST] Manually searching for player...</color>", this);
            FindPlayerDamageable();
            
            if (playerDamageable != null)
            {
                Debug.Log($"<color=green>[DeathMenu TEST] ✓ Player found: {playerDamageable.gameObject.name}</color>", this);
            }
            else
            {
                Debug.LogError("<color=red>[DeathMenu TEST] ✗ Player NOT found!</color>", this);
            }
        }

        [ContextMenu("Test/Subscribe to Player")]
        private void TestSubscribe()
        {
            Debug.Log("<color=magenta>[DeathMenu TEST] Manually subscribing to player...</color>", this);
            TrySubscribeToPlayer();
        }

        /// <summary>
        /// Quits the game (only works in a build)
        /// </summary>
        public void QuitGame()
        {
            Debug.Log("[DeathMenu] Quitting game...");
            
            // Reset time scale before quitting
            if (pauseOnDeath)
            {
                Time.timeScale = previousTimeScale;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
