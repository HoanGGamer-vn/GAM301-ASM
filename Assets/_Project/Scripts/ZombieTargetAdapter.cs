using UnityEngine;
using ActionGameFramework.Health;
using Core.Health;

/// <summary>
/// Adapter that makes Akila FPS zombies targetable by Tower Defense towers.
/// Bridges Akila.FPSFramework.Damageable with TD Template's Targetable system.
/// 
/// HOW TO USE:
/// 1. Add this component to zombie prefabs
/// 2. Assign "Enemy" SimpleAlignment asset to enemyAlignment field
/// 3. Tower will now auto-target and shoot this zombie
/// </summary>
public class ZombieTargetAdapter : Targetable
{
    [Header("References")]
    [Tooltip("The Akila Damageable component (auto-found if null)")]
    [SerializeField] private Akila.FPSFramework.Damageable akilaDamageable;

    [Header("TD Template Alignment")]
    [Tooltip("REQUIRED: Assign 'Enemy' SimpleAlignment asset from UnityTechnologies/TowerDefenseTemplate/Data/Alignments/Enemy.asset")]
    [SerializeField] private SimpleAlignment enemyAlignment;

    private bool isInitialized = false;

    protected override void Awake()
    {
        // Find Akila Damageable if not assigned
        if (akilaDamageable == null)
        {
            akilaDamageable = GetComponent<Akila.FPSFramework.Damageable>();
        }

        if (akilaDamageable == null)
        {
            Debug.LogError("[ZombieTargetAdapter] No Akila.FPSFramework.Damageable found!", this);
            enabled = false;
            return;
        }

        // Validate Enemy alignment is assigned
        if (enemyAlignment == null)
        {
            Debug.LogError("[ZombieTargetAdapter] Enemy alignment not assigned! Please assign Assets/UnityTechnologies/TowerDefenseTemplate/Data/Alignments/Enemy.asset", this);
            enabled = false;
            return;
        }

        // Setup TD Template Damageable configuration
        InitializeTDDamageable();

        base.Awake();
    }

    private void InitializeTDDamageable()
    {
        // Create configuration that mirrors Akila Damageable
        configuration = new Damageable
        {
            maxHealth = akilaDamageable.maxHealth,
            startingHealth = akilaDamageable.health,
            alignment = new SerializableIAlignmentProvider
            {
                unityObjectReference = enemyAlignment
            }
        };
        
        // Initialize health
        configuration.Init();
        
        isInitialized = true;
    }

    /// <summary>
    /// Called by Tower's projectiles/weapons when dealing damage
    /// </summary>
    public override void TakeDamage(float damageValue, Vector3 damagePoint, IAlignmentProvider alignment)
    {
        if (!isInitialized || akilaDamageable == null) return;

        // Forward damage to Akila system (damageSource null = tower)
        akilaDamageable.Damage(damageValue, null);

        // Also update TD configuration for consistency
        HealthChangeInfo info;
        bool tookDamage = configuration.TakeDamage(damageValue, alignment, out info);

        // Trigger hit event for VFX/SFX if damage was applied
        // Note: Cannot invoke base.hit directly, let DamageableBehaviour handle it internally
    }

    /// <summary>
    /// Sync health from Akila Damageable (called each frame or when needed)
    /// </summary>
    private void Update()
    {
        if (!isInitialized || akilaDamageable == null) return;

        // Sync current health to TD configuration
        configuration.SetHealth(akilaDamageable.health);
    }

    /// <summary>
    /// Reset when zombie is returned to pool
    /// </summary>
    public void ResetForPooling()
    {
        if (!isInitialized) return;

        // Re-sync health from Akila Damageable
        configuration.SetMaxHealth(akilaDamageable.maxHealth, akilaDamageable.health);
        configuration.Init();
    }
}
