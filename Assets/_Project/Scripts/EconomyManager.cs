using UnityEngine;

/// <summary>
/// Manages the player's economy (money/currency) system.
/// Subscribes to game events to handle money rewards and broadcasts money changes.
/// Follows SOLID principles with zero tight coupling.
/// </summary>
public class EconomyManager : MonoBehaviour
{
    #region Singleton
    /// <summary>
    /// Singleton instance for easy access from TowerSocket and other systems.
    /// </summary>
    public static EconomyManager Instance { get; private set; }
    #endregion

    #region Inspector Fields
    [Header("Economy Settings")]
    [SerializeField] private int startingMoney = 500;
    [Tooltip("Enable to see money changes in console")]
    [SerializeField] private bool debugLogs = false;
    #endregion

    #region Private Variables
    private int currentMoney;
    #endregion

    #region Properties
    /// <summary>
    /// Current amount of money the player has (read-only).
    /// </summary>
    public int CurrentMoney => currentMoney;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        // Singleton setup
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.LogWarning("[EconomyManager] Multiple instances detected! Destroying duplicate.");
            Destroy(gameObject);
            return;
        }

        currentMoney = startingMoney;
    }

    private void OnEnable()
    {
        // Subscribe to enemy reward events
        GameEvents.OnEnemyRewardEarned += HandleEnemyReward;
    }

    private void OnDisable()
    {
        // Unsubscribe to prevent memory leaks
        GameEvents.OnEnemyRewardEarned -= HandleEnemyReward;
    }

    private void OnDestroy()
    {
        // Clean up singleton reference
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        // Broadcast initial money state
        GameEvents.OnMoneyChanged?.Invoke(currentMoney);
    }
    #endregion

    #region Event Handlers
    /// <summary>
    /// Handles enemy death rewards by adding money.
    /// </summary>
    /// <param name="rewardAmount">Amount of money earned from the kill</param>
    private void HandleEnemyReward(int rewardAmount)
    {
        AddMoney(rewardAmount);
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Adds money to the player's balance and broadcasts the change.
    /// </summary>
    /// <param name="amount">Amount to add (must be positive)</param>
    public void AddMoney(int amount)
    {
        if (amount <= 0)
        {
            Debug.LogWarning($"[EconomyManager] Attempted to add invalid amount: {amount}");
            return;
        }

        currentMoney += amount;

        if (debugLogs)
        {
            Debug.Log($"[EconomyManager] +{amount} money. Total: {currentMoney}");
        }

        // Broadcast money change to all listeners
        GameEvents.OnMoneyChanged?.Invoke(currentMoney);
    }

    /// <summary>
    /// Attempts to spend money. Returns true if successful, false if insufficient funds.
    /// </summary>
    /// <param name="cost">Amount to spend (must be positive)</param>
    /// <returns>True if purchase succeeded, false if insufficient funds or invalid cost</returns>
    public bool TrySpendMoney(int cost)
    {
        if (cost <= 0)
        {
            Debug.LogWarning($"[EconomyManager] Attempted to spend invalid amount: {cost}");
            return false;
        }

        if (currentMoney < cost)
        {
            if (debugLogs)
            {
                Debug.Log($"[EconomyManager] Insufficient funds! Need: {cost}, Have: {currentMoney}");
            }
            return false;
        }

        currentMoney -= cost;

        if (debugLogs)
        {
            Debug.Log($"[EconomyManager] -{cost} money. Remaining: {currentMoney}");
        }

        // Broadcast money change to all listeners
        GameEvents.OnMoneyChanged?.Invoke(currentMoney);

        return true;
    }
    #endregion
}
