using UnityEngine;
using TMPro;

/// <summary>
/// Simple UI component that displays the player's current money.
/// Listens to economy events and updates the display accordingly.
/// Zero coupling - uses only the global event bus.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class UI_EconomyDisplay : MonoBehaviour
{
    #region Inspector Fields
    [Header("Display Settings")]
    [Tooltip("Prefix to show before the money value (e.g., '$', 'Credits: ')")]
    [SerializeField] private string moneyPrefix = "$";
    
    [Tooltip("Suffix to show after the money value (e.g., nothing, ' Gold')")]
    [SerializeField] private string moneySuffix = "";
    #endregion

    #region Private Variables
    private TextMeshProUGUI moneyText;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        moneyText = GetComponent<TextMeshProUGUI>();
        
        // Set default text
        UpdateMoneyDisplay(0);
    }

    private void OnEnable()
    {
        // Subscribe to money change events
        GameEvents.OnMoneyChanged += UpdateMoneyDisplay;
    }

    private void OnDisable()
    {
        // Unsubscribe to prevent memory leaks
        GameEvents.OnMoneyChanged -= UpdateMoneyDisplay;
    }
    #endregion

    #region Event Handlers
    /// <summary>
    /// Updates the displayed money value when the economy changes.
    /// </summary>
    /// <param name="newAmount">The new total money amount</param>
    private void UpdateMoneyDisplay(int newAmount)
    {
        if (moneyText != null)
        {
            moneyText.text = $"{moneyPrefix}{newAmount}{moneySuffix}";
        }
    }
    #endregion
}
