using UnityEngine;
using StarterAssets;

namespace ASM.Input
{
    /// <summary>
    /// Mobile Input Adapter – receives virtual input calls from UIVirtualInput
    /// and forwards them to StarterAssetsInputs.
    ///
    /// Place this on the same GameObject as StarterAssetsInputs (Player root).
    /// UIVirtualInput will auto-find it via FindFirstObjectByType.
    /// </summary>
    [AddComponentMenu("ASM/Input/Mobile Input Adapter")]
    public class MobileInputAdapter : MonoBehaviour
    {
        [Header("References (auto-resolved if empty)")]
        [SerializeField] private StarterAssetsInputs starterInputs;

        [Header("Settings")]
        [Tooltip("Enable / disable all mobile input at runtime.")]
        [SerializeField] private bool mobileInputEnabled = true;

        private void Start()
        {
            if (starterInputs == null)
                starterInputs = GetComponent<StarterAssetsInputs>();

            if (starterInputs == null)
                Debug.LogError("[MobileInputAdapter] StarterAssetsInputs not found!", this);
        }

        // ───────────────────── Public API (called by UIVirtualInput) ─────────────────────

        public bool IsMobileInputEnabled() => mobileInputEnabled;

        public void SetMobileInputEnabled(bool enabled) => mobileInputEnabled = enabled;

        public void VirtualMoveInput(Vector2 moveDirection)
        {
            if (!mobileInputEnabled || starterInputs == null) return;
            starterInputs.MoveInput(moveDirection);
        }

        public void VirtualLookInput(Vector2 lookDirection)
        {
            if (!mobileInputEnabled || starterInputs == null) return;
            starterInputs.LookInput(lookDirection);
        }

        public void VirtualJumpInput(bool jumpState)
        {
            if (!mobileInputEnabled || starterInputs == null) return;
            starterInputs.JumpInput(jumpState);
        }

        public void VirtualSprintInput(bool sprintState)
        {
            if (!mobileInputEnabled || starterInputs == null) return;
            starterInputs.SprintInput(sprintState);
        }

        public void VirtualCrouchInput(bool crouchState)
        {
            if (!mobileInputEnabled || starterInputs == null) return;
            // StarterAssets doesn't have built-in crouch – forward as a log for now
            Debug.Log($"[MobileInputAdapter] Crouch: {crouchState}");
        }
    }
}
