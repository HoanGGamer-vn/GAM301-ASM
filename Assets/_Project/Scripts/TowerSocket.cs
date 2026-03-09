using UnityEngine;
using Akila.FPSFramework;

/// <summary>
/// Buildable tower socket using Akila FPS Framework's Interactable system.
/// Players can approach and interact to build a tower if they have enough money.
/// Integrates seamlessly with InteractionsManager (already on player).
/// </summary>
public class TowerSocket : MonoBehaviour, IInteractable
{
    #region Inspector Fields
    [Header("Tower Settings")]
    [Tooltip("The tower prefab to spawn when built")]
    [SerializeField] private GameObject towerPrefab;

    [Tooltip("Cost in currency to build this tower")]
    [SerializeField] private int buildCost = 100;

    [Header("Interaction Settings")]
    [Tooltip("Is this an instant interaction? If false, player must hold the interact button")]
    [SerializeField] private bool instantBuild = false;

    [Tooltip("Name shown in the interaction prompt")]
    [SerializeField] private string interactionText = "Build Tower";

    [Header("Visual Feedback")]
    [Tooltip("Hologram visual that shows what will be built (child GameObject, will auto show/hide)")]
    [SerializeField] private GameObject hologram;

    [Tooltip("Particle effect to play when tower is built")]
    [SerializeField] private GameObject buildEffectPrefab;

    [Tooltip("Distance at which hologram becomes visible")]
    [SerializeField] private float hologramVisibilityRange = 5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;
    #endregion

    #region Private Variables
    private bool isBuilt = false;
    private Transform playerTransform;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        // Ensure hologram is hidden at start
        if (hologram != null)
        {
            hologram.SetActive(false);
        }
    }

    private void Start()
    {
        // Find player for hologram visibility check
        var characterManager = FindFirstObjectByType<CharacterManager>();
        if (characterManager != null)
        {
            playerTransform = characterManager.transform;
        }
    }

    private void Update()
    {
        // Show/hide hologram based on player distance
        if (playerTransform != null && hologram != null && !isBuilt)
        {
            float distance = Vector3.Distance(transform.position, playerTransform.position);
            hologram.SetActive(distance <= hologramVisibilityRange);
        }
    }
    #endregion

    #region IInteractable Implementation (Akila Framework)
    /// <summary>
    /// Whether this is an instant interaction or requires holding.
    /// Akila's InteractionsManager will handle the hold duration automatically.
    /// </summary>
    public bool isInstant => instantBuild;

    /// <summary>
    /// Returns the interaction prompt text with cost.
    /// Displayed in Akila's interaction UI.
    /// </summary>
    public string GetInteractionName()
    {
        if (isBuilt)
        {
            return "Tower Built";
        }

        return $"{interactionText} (${buildCost})";
    }

    /// <summary>
    /// Called by Akila's InteractionsManager when player interacts.
    /// Attempts to build the tower by spending money.
    /// </summary>
    /// <param name="source">The InteractionsManager that triggered this interaction</param>
    public void Interact(InteractionsManager source)
    {
        if (isBuilt)
        {
            LogDebug("Tower already built at this socket!");
            return;
        }

        if (towerPrefab == null)
        {
            Debug.LogError("[TowerSocket] Tower prefab is not assigned!", this);
            return;
        }

        // Try to spend money
        if (EconomyManager.Instance == null)
        {
            Debug.LogError("[TowerSocket] EconomyManager.Instance is null!");
            return;
        }

        bool purchaseSuccessful = EconomyManager.Instance.TrySpendMoney(buildCost);

        if (purchaseSuccessful)
        {
            BuildTower();
        }
        else
        {
            LogDebug($"Not enough money to build tower! Need: ${buildCost}");
        }
    }
    #endregion

    #region Tower Building
    /// <summary>
    /// Spawns the tower, plays effects, and disables this socket.
    /// </summary>
    private void BuildTower()
    {
        LogDebug($"Building tower at {transform.position}");

        // Hide hologram
        if (hologram != null)
        {
            hologram.SetActive(false);
        }

        // Spawn the actual tower
        GameObject tower = Instantiate(towerPrefab, transform.position, transform.rotation);
        tower.name = $"{towerPrefab.name} (Built)";

        // Play build effect
        if (buildEffectPrefab != null)
        {
            GameObject effect = Instantiate(buildEffectPrefab, transform.position, Quaternion.identity);
            Destroy(effect, 3f);
        }

        // Mark as built and disable this component
        isBuilt = true;
        enabled = false; // InteractionsManager won't detect disabled components

        // Optionally hide the socket mesh
        MeshRenderer socketRenderer = GetComponent<MeshRenderer>();
        if (socketRenderer != null)
        {
            socketRenderer.enabled = false;
        }

        LogDebug("Tower built successfully!");
    }
    #endregion

    #region Debug
    private void LogDebug(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log($"[TowerSocket] {message}");
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Visualize hologram visibility range
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, hologramVisibilityRange);
    }
    #endregion
}
