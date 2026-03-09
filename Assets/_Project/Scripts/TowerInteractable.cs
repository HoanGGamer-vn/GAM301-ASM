using UnityEngine;
using Akila.FPSFramework;
using TowerDefense.Towers;

/// <summary>
/// Makes the Tower interactable from FPS framework, allowing upgrade actions.
/// Automatically added when tower is built. Like World War Z - build once, upgrade only.
/// </summary>
public class TowerInteractable : MonoBehaviour, IInteractable
{
    #region Inspector Fields
    [Header("Interaction Settings")]
    [Tooltip("Hold to upgrade")]
    [SerializeField] private bool holdToUpgrade = true;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;
    #endregion

    #region Private Variables
    private Tower tower;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        tower = GetComponent<Tower>();
        if (tower == null)
        {
            Debug.LogError("[TowerInteractable] No Tower component found!", this);
            enabled = false;
        }
    }
    #endregion

    #region IInteractable Implementation
    public bool isInstant => !holdToUpgrade;

    public string GetInteractionName()
    {
        if (tower == null) return "Invalid Tower";

        // Check if can upgrade
        if (!tower.isAtMaxLevel)
        {
            int upgradeCost = tower.GetCostForNextLevel();
            return $"Nâng cấp {tower.towerName} Cấp {tower.currentLevel + 2} (${upgradeCost})";
        }
        
        // Max level - disable interaction (WWZ style)
        enabled = false;
        return "";
    }

    public void Interact(InteractionsManager source)
    {
        if (tower == null) return;

        // WWZ style: Can only upgrade, cannot sell once built
        if (!tower.isAtMaxLevel)
        {
            TryUpgradeTower();
        }
        else
        {
            LogDebug("Tower is already at max level!");
        }
    }
    #endregion

    #region Tower Actions
    private void TryUpgradeTower()
    {
        int upgradeCost = tower.GetCostForNextLevel();

        if (upgradeCost < 0)
        {
            LogDebug("Cannot upgrade - already at max level");
            return;
        }

        if (EconomyManager.Instance == null)
        {
            Debug.LogError("[TowerInteractable] EconomyManager.Instance is null!");
            return;
        }

        // Try to spend money
        bool canAfford = EconomyManager.Instance.TrySpendMoney(upgradeCost);

        if (canAfford)
        {
            bool upgraded = tower.UpgradeTower();
            if (upgraded)
            {
                LogDebug($"Upgraded to level {tower.currentLevel + 1}!");
                
                // Check if reached max level after upgrade
                if (tower.isAtMaxLevel)
                {
                    LogDebug("Tower reached max level! Disabling interaction.");
                    enabled = false;
                }
            }
            else
            {
                // Refund if upgrade failed
                EconomyManager.Instance.AddMoney(upgradeCost);
                Debug.LogWarning("[TowerInteractable] Upgrade failed, money refunded");
            }
        }
        else
        {
            LogDebug($"Not enough money! Need: ${upgradeCost}, Have: ${EconomyManager.Instance.CurrentMoney}");
        }
    }
    #endregion

    #region Debug
    private void LogDebug(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log($"[TowerInteractable] {message}");
        }
    }
    #endregion
}

