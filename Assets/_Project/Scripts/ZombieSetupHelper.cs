using UnityEngine;
using Core.Health;

/// <summary>
/// Auto-setup component for zombies to work with Tower Defense towers.
/// Add this to zombie prefabs to automatically add required components.
/// </summary>
[ExecuteInEditMode]
public class ZombieSetupHelper : MonoBehaviour
{
    [Header("Auto-Setup")]
    [SerializeField] private bool isSetupComplete = false;
    
    [Header("Manual Assignment Required")]
    [Tooltip("Drag Enemy.asset from UnityTechnologies/TowerDefenseTemplate/Data/Alignments/")]
    [SerializeField] private SimpleAlignment enemyAlignment;

    private void Awake()
    {
        // Only run once
        if (!isSetupComplete)
        {
            SetupZombie();
            isSetupComplete = true;
        }
    }

    private void SetupZombie()
    {
        // 1. Ensure zombie has a collider for tower targeting
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule == null)
        {
            capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0, 1f, 0);
            capsule.radius = 0.3f;
            capsule.height = 2f;
            capsule.isTrigger = false; // Must be solid for tower trigger detection
            Debug.Log($"[ZombieSetupHelper] Added CapsuleCollider to {gameObject.name}");
        }

        // 2. Ensure zombie has ZombieTargetAdapter
        ZombieTargetAdapter adapter = GetComponent<ZombieTargetAdapter>();
        if (adapter == null)
        {
            adapter = gameObject.AddComponent<ZombieTargetAdapter>();
            Debug.Log($"[ZombieSetupHelper] Added ZombieTargetAdapter to {gameObject.name}");
        }

        // 3. Note: Enemy alignment must be manually assigned in Inspector
        if (enemyAlignment != null && adapter != null)
        {
            Debug.Log($"[ZombieSetupHelper] Setup complete for {gameObject.name} with Enemy alignment");
        }
        else
        {
            Debug.LogWarning($"[ZombieSetupHelper] {gameObject.name} setup incomplete! Please assign Enemy.asset in Inspector");
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Force Setup Now")]
    private void ForceSetup()
    {
        isSetupComplete = false;
        SetupZombie();
    }
#endif
}
