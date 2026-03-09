using UnityEngine;
using Akila.FPSFramework;
using TowerDefense.Towers;
using TowerDefense.Towers.Placement;

/// <summary>
/// Adapter that bridges Unity's Tower Defense Template with Akila FPS Framework's Interactable system.
/// Allows FPS players to interact with placement areas to build tower defense towers.
/// </summary>
[RequireComponent(typeof(SingleTowerPlacementArea))]
public class TowerPlacementInteractable : MonoBehaviour, IInteractable
{
    #region Inspector Fields
    [Header("Tower Settings")]
    [Tooltip("The tower prefab to build (must have Tower component from Unity TD Template)")]
    [SerializeField] private Tower towerPrefab;

    [Header("Interaction Settings")]
    [Tooltip("Is this instant or requires holding?")]
    [SerializeField] private bool instantBuild = false;

    [Tooltip("Text shown in interaction prompt")]
    [SerializeField] private string interactionText = "Build";

    [Header("Visual Feedback")]
    [Tooltip("Hologram that appears when player is nearby")]
    [SerializeField] private GameObject hologram;

    [Tooltip("Distance to show hologram")]
    [SerializeField] private float hologramRange = 5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;
    #endregion

    #region Private Variables
    private SingleTowerPlacementArea placementArea;
    private bool isBuilt = false;
    private Transform playerTransform;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        placementArea = GetComponent<SingleTowerPlacementArea>();

        if (hologram != null)
        {
            hologram.SetActive(false);
        }
    }

    private void Start()
    {
        // Find player
        var characterManager = FindFirstObjectByType<CharacterManager>();
        if (characterManager != null)
        {
            playerTransform = characterManager.transform;
        }

        // Validate tower prefab
        if (towerPrefab == null)
        {
            Debug.LogError("[TowerPlacementInteractable] Tower prefab not assigned!", this);
            enabled = false;
            return;
        }
    }

    private void Update()
    {
        // Show/hide hologram based on distance
        if (playerTransform != null && hologram != null && !isBuilt)
        {
            float distance = Vector3.Distance(transform.position, playerTransform.position);
            hologram.SetActive(distance <= hologramRange);
        }
    }
    #endregion

    #region IInteractable Implementation
    public bool isInstant => instantBuild;

    public string GetInteractionName()
    {
        if (isBuilt)
        {
            return "Tower Placed";
        }

        if (towerPrefab == null)
        {
            return "Invalid Tower";
        }

        int cost = towerPrefab.purchaseCost;
        string towerName = !string.IsNullOrEmpty(towerPrefab.towerName) 
            ? towerPrefab.towerName 
            : towerPrefab.name;

        return $"{interactionText} {towerName} (${cost})";
    }

    public void Interact(InteractionsManager source)
    {
        if (isBuilt)
        {
            LogDebug("Tower already built here!");
            return;
        }

        if (towerPrefab == null)
        {
            Debug.LogError("[TowerPlacementInteractable] Tower prefab is null!", this);
            return;
        }

        // Check if can afford
        int cost = towerPrefab.purchaseCost;

        if (EconomyManager.Instance == null)
        {
            Debug.LogError("[TowerPlacementInteractable] EconomyManager.Instance is null!");
            return;
        }

        bool canAfford = EconomyManager.Instance.TrySpendMoney(cost);

        if (canAfford)
        {
            BuildTower();
        }
        else
        {
            LogDebug($"Not enough money! Need: ${cost}, Have: ${EconomyManager.Instance.CurrentMoney}");
        }
    }
    #endregion

    #region Tower Building
    private void BuildTower()
    {
        LogDebug($"Building {towerPrefab.towerName} at {transform.position}");

        // Hide hologram
        if (hologram != null)
        {
            hologram.SetActive(false);
        }

        // Check if placement area is valid
        var fitStatus = placementArea.Fits(new Core.Utilities.IntVector2(0, 0), towerPrefab.dimensions);
        if (fitStatus != TowerFitStatus.Fits)
        {
            Debug.LogWarning("[TowerPlacementInteractable] Placement area is occupied!");
            // Refund money
            EconomyManager.Instance.AddMoney(towerPrefab.purchaseCost);
            return;
        }

        // Instantiate tower
        Tower tower = Instantiate(towerPrefab);
        tower.transform.position = transform.position;
        tower.transform.rotation = transform.rotation;
        
        // Initialize with placement area
        tower.Initialize(placementArea, new Core.Utilities.IntVector2(0, 0));

        // Make tower interactable for FPS player (upgrade/sell)
        SetupTowerInteraction(tower);

        isBuilt = true;

        LogDebug("Tower built successfully!");
        
        // Destroy ONLY this component so InteractionsManager can't find it anymore
        // Keep the GameObject and SingleTowerPlacementArea for Tower.Sell() to use
        Destroy(this);
    }

    private void SetupTowerInteraction(Tower tower)
    {
        // Add TowerInteractable component for upgrade/sell functionality
        TowerInteractable interactable = tower.gameObject.AddComponent<TowerInteractable>();

        // Ensure the tower has a Collider so InteractionsManager.OverlapSphere can detect it
        Collider col = tower.GetComponent<Collider>();
        if (col == null)
        {
            // Add a trigger collider for interaction detection only
            BoxCollider box = tower.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 3f, 2f);
            box.center = new Vector3(0f, 1.5f, 0f);
            LogDebug("Added BoxCollider (trigger) for interaction detection");
        }

        // Set layer to Interactable so InteractionsManager can find it
        // Check if "Interactable" layer exists (should be defined in Akila Framework)
        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (interactableLayer != -1)
        {
            tower.gameObject.layer = interactableLayer;
            LogDebug($"Set tower layer to Interactable ({interactableLayer})");
        }
        else
        {
            // Fallback: use Default layer — make sure interactableMask includes it
            LogDebug("'Interactable' layer not found. Tower stays on current layer. " +
                     "Ensure InteractionsManager.interactableMask includes this layer.");
        }

        LogDebug("Added TowerInteractable component for upgrade/sell");
    }
    #endregion

    #region Debug
    private void LogDebug(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log($"[TowerPlacementInteractable] {message}");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, hologramRange);
    }
    #endregion
}
