using UnityEngine;

namespace StarterAssets
{
    public class UICanvasControllerInput : MonoBehaviour
    {

        [Header("Output")]
        public StarterAssetsInputs starterAssetsInputs;

        private void Start()
        {
            // Auto-assign if not set
            if (starterAssetsInputs == null)
            {
                starterAssetsInputs = FindFirstObjectByType<StarterAssetsInputs>();
                
                if (starterAssetsInputs == null)
                {
                    Debug.LogError("[UICanvasControllerInput] StarterAssetsInputs not found in scene! " +
                                   "Please ensure Player has StarterAssetsInputs component.");
                }
            }
        }

        public void VirtualMoveInput(Vector2 virtualMoveDirection)
        {
            starterAssetsInputs.MoveInput(virtualMoveDirection);
        }

        public void VirtualLookInput(Vector2 virtualLookDirection)
        {
            starterAssetsInputs.LookInput(virtualLookDirection);
        }

        public void VirtualJumpInput(bool virtualJumpState)
        {
            starterAssetsInputs.JumpInput(virtualJumpState);
        }

        public void VirtualSprintInput(bool virtualSprintState)
        {
            starterAssetsInputs.SprintInput(virtualSprintState);
        }

        // Mobile FPS Actions - Added for Akila FPS Framework integration
        public void VirtualShootInput(bool virtualShootState)
        {
            starterAssetsInputs.shoot = virtualShootState;
        }

        /// <summary>
        /// For tap/click: triggers interact once (instant interactions).
        /// Connect to UIVirtualButton → buttonClickOutputEvent
        /// </summary>
        public void VirtualInteractInput()
        {
            starterAssetsInputs.interact = true;
        }

        /// <summary>
        /// For hold interactions (e.g., build tower): receives press/release state.
        /// Connect to UIVirtualButton → buttonStateOutputEvent
        /// When held, interact stays true; on release it goes false.
        /// </summary>
        public void VirtualInteractInput(bool virtualInteractState)
        {
            starterAssetsInputs.interact = virtualInteractState;
        }

        public void VirtualReloadInput()
        {
            starterAssetsInputs.reload = true;
        }
        
    }

}
