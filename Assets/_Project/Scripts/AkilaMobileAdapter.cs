using UnityEngine;
using StarterAssets;
using Akila.FPSFramework;

/// <summary>
/// Bridge script that reads mobile input booleans from StarterAssetsInputs
/// and drives Akila FPS Framework's Shooting, Reloading, and Interaction systems.
/// 
/// Attach this to the Player root GameObject (same object that has StarterAssetsInputs).
/// </summary>
[AddComponentMenu("Bridge/Akila Mobile Adapter")]
[DefaultExecutionOrder(-10)] // Run BEFORE InteractionsManager so virtual interact input is ready in the same frame
public class AkilaMobileAdapter : MonoBehaviour
{
    // ───────────────────────── References ─────────────────────────

    [Header("Starter Assets")]
    [Tooltip("Reference to StarterAssetsInputs (auto-resolved if left empty).")]
    [SerializeField] private StarterAssetsInputs starterInputs;

    [Header("Akila – auto-resolved at Start if left empty")]
    [Tooltip("The player's Inventory component (usually on the weapon holder child).")]
    [SerializeField] private Inventory inventory;

    [Tooltip("The player's InteractionsManager component.")]
    [SerializeField] private InteractionsManager interactionsManager;

    [Tooltip("The player's CharacterInput component (for movement/look bridging).")]
    [SerializeField] private CharacterInput characterInput;

    // ───────────────────────── Cached State ─────────────────────────

    private Firearm cachedFirearm;
    private InventoryItem lastItem;

    // ───────────────────────── Lifecycle ─────────────────────────

    private void Start()
    {
        // Auto-resolve references if not assigned in the Inspector
        if (starterInputs == null)
            starterInputs = GetComponent<StarterAssetsInputs>();

        if (inventory == null)
            inventory = GetComponentInChildren<Inventory>();

        if (interactionsManager == null)
            interactionsManager = GetComponent<InteractionsManager>();

        if (characterInput == null)
            characterInput = GetComponent<CharacterInput>();

        // Warn about missing references
        if (starterInputs == null)
            Debug.LogError("[AkilaMobileAdapter] StarterAssetsInputs not found!", this);

        if (inventory == null)
            Debug.LogError("[AkilaMobileAdapter] Akila Inventory not found! Make sure it exists in a child object.", this);

        if (interactionsManager == null)
            Debug.LogWarning("[AkilaMobileAdapter] InteractionsManager not found – Interact button will do nothing.", this);

        // Auto-enable virtual input on CharacterInput
        if (characterInput != null)
        {
            characterInput.enableVirtualInput = true;
        }
        else
        {
            Debug.LogError("[AkilaMobileAdapter] CharacterInput not found – Movement/Look bridging disabled.", this);
        }
    }

    private void Update()
    {
        if (starterInputs == null) return;

        // Bridge Movement & Look from StarterAssetsInputs → CharacterInput
        BridgeMovementAndLook();

        Firearm firearm = GetCurrentFirearm();

        HandleShoot(firearm);
        HandleReload(firearm);
        HandleInteract();
    }

    // ───────────────────────── Movement & Look Bridge ─────────────────────────

    /// <summary>
    /// Feeds mobile joystick (move) and touch zone (look) values from
    /// StarterAssetsInputs into CharacterInput's virtual input fields every frame.
    /// </summary>
    private void BridgeMovementAndLook()
    {
        if (characterInput == null) return;

        // Move: joystick writes to starterInputs.move
        characterInput.virtualMoveInput = starterInputs.move;

        // Look: touch zone writes to starterInputs.look
        characterInput.virtualLookInput = starterInputs.look;

        // Jump
        if (starterInputs.jump)
        {
            characterInput.virtualJumpInput = true;
            starterInputs.jump = false; // consume
        }

        // Sprint
        characterInput.virtualSprintInput = starterInputs.sprint;
    }

    // ───────────────────────── Shoot ─────────────────────────

    /// <summary>
    /// While the mobile shoot button is held, call Firearm.Fire() every frame.
    /// Fire() already enforces fire-rate (fireTimer) and readiness checks,
    /// so duplicate calls within the same frame are safely ignored.
    /// </summary>
    private void HandleShoot(Firearm firearm)
    {
        if (!starterInputs.shoot || firearm == null) return;

        // Auto-reload when empty (mirrors Akila's own ItemInput path)
        if (firearm.remainingAmmoCount <= 0)
        {
            if (firearm.preset != null && firearm.preset.canAutomaticallyReload)
                firearm.Reload();

            return; // Don't try to fire with 0 ammo
        }

        // Fire – the method already checks readyToFire, firePrevented, fireTimer
        firearm.Fire();
    }

    // ───────────────────────── Reload ─────────────────────────

    /// <summary>
    /// On tap, trigger Reload() then consume the boolean.
    /// Reload() already checks readyToReload internally.
    /// </summary>
    private void HandleReload(Firearm firearm)
    {
        if (!starterInputs.reload) return;

        firearm?.Reload();

        // Consume – one tap = one reload attempt
        starterInputs.reload = false;
    }

    // ───────────────────────── Interact ─────────────────────────

    private bool interactWasTriggered;

    /// <summary>
    /// Injects interact input into InteractionsManager's virtual fields.
    /// InteractionsManager handles finding the closest interactable, HUD display,
    /// hold duration, and executing the interaction — all natively.
    /// 
    /// Supports two modes:
    /// 1. Tap (instant): VirtualInteractInput() sets interact=true once → consumed here as trigger
    /// 2. Hold (tower build): VirtualInteractInput(bool) keeps interact=true while held → forwarded as hold
    /// </summary>
    private void HandleInteract()
    {
        if (interactionsManager == null) return;

        bool interactNow = starterInputs.interact;

        // Detect rising edge (false→true) for trigger
        if (interactNow && !interactWasTriggered)
        {
            interactionsManager.virtualInteractTriggered = true;
        }

        // Forward hold state directly
        interactionsManager.virtualInteractHeld = interactNow;

        interactWasTriggered = interactNow;
    }

    // ───────────────────────── Helpers ─────────────────────────

    /// <summary>
    /// Returns the currently equipped Firearm, or null if the active item isn't a Firearm.
    /// Caches the result and only re-queries when the active item changes.
    /// </summary>
    private Firearm GetCurrentFirearm()
    {
        if (inventory == null) return null;

        InventoryItem current = inventory.currentItem;

        // Re-cache only when the equipped item changes
        if (current != lastItem)
        {
            lastItem = current;
            cachedFirearm = current as Firearm;
        }

        return cachedFirearm;
    }
}
