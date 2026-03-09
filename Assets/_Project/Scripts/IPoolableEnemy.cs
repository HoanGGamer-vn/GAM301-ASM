using UnityEngine;

namespace AkilaFPS.WaveSystem
{
    /// <summary>
    /// Interface for enemies that can be pooled and reused.
    /// Implement this to ensure proper reset when an enemy is retrieved from the pool.
    /// 
    /// IMPLEMENTATION EXAMPLE:
    /// <code>
    /// public class ZombieEnemy : MonoBehaviour, IPoolableEnemy
    /// {
    ///     [SerializeField] private int baseCost = 10;
    ///     private Damageable damageable;
    ///     private NavMeshAgent navAgent;
    ///     private Animator animator;
    ///     
    ///     public int Cost => baseCost;
    ///     
    ///     private void Awake()
    ///     {
    ///         damageable = GetComponent&lt;Damageable&gt;();
    ///         navAgent = GetComponent&lt;NavMeshAgent&gt;();
    ///         animator = GetComponent&lt;Animator&gt;();
    ///     }
    ///     
    ///     public void OnPoolSpawn()
    ///     {
    ///         // Reset health
    ///         if (damageable != null)
    ///         {
    ///             damageable.health = damageable.maxHealth;
    ///             damageable.DeadConfirmed = false;
    ///         }
    ///         
    ///         // Reset NavMesh
    ///         if (navAgent != null)
    ///         {
    ///             navAgent.enabled = true;
    ///             navAgent.isStopped = false;
    ///             navAgent.ResetPath();
    ///         }
    ///         
    ///         // Reset animation
    ///         if (animator != null)
    ///         {
    ///             animator.Rebind();
    ///             animator.Update(0f);
    ///         }
    ///         
    ///         // Reset any custom state
    ///         // ...
    ///         
    ///         gameObject.SetActive(true);
    ///     }
    ///     
    ///     public void OnPoolDespawn()
    ///     {
    ///         // Disable NavMesh to save performance
    ///         if (navAgent != null)
    ///         {
    ///             navAgent.isStopped = true;
    ///             navAgent.enabled = false;
    ///         }
    ///         
    ///         // Stop any ongoing coroutines
    ///         StopAllCoroutines();
    ///         
    ///         gameObject.SetActive(false);
    ///     }
    /// }
    /// </code>
    /// </summary>
    public interface IPoolableEnemy
    {
        /// <summary>
        /// Budget cost of this enemy type.
        /// Higher cost = stronger/more expensive enemy.
        /// Example: Basic zombie = 10, Elite soldier = 50, Boss = 200
        /// </summary>
        int Cost { get; }

        /// <summary>
        /// Called when this enemy is retrieved from the pool and spawned into the scene.
        /// Use this to reset all state (health, navmesh, animations, AI, etc.)
        /// 
        /// CRITICAL CHECKLIST:
        /// - Reset Damageable (health, DeadConfirmed flag)
        /// - Reset NavMeshAgent (enabled, path, velocity)
        /// - Reset Animator (Rebind to clear all states)
        /// - Reset AI state machine
        /// - Reset hitboxes/colliders
        /// - Clear any cached targets
        /// - Reset timers/cooldowns
        /// - Re-enable components
        /// </summary>
        void OnPoolSpawn();

        /// <summary>
        /// Called when this enemy is returned to the pool (died or despawned).
        /// Use this to clean up and disable expensive components.
        /// 
        /// OPTIMIZATION CHECKLIST:
        /// - Disable NavMeshAgent (saves CPU)
        /// - Stop all coroutines
        /// - Clear event subscriptions
        /// - Disable audio sources
        /// - Disable particle effects
        /// - SetActive(false)
        /// </summary>
        void OnPoolDespawn();
    }

    /// <summary>
    /// Extension helper for getting enemy cost from GameObjects.
    /// </summary>
    public static class EnemyPoolExtensions
    {
        /// <summary>
        /// Gets the cost of an enemy prefab. Returns default cost if no IPoolableEnemy found.
        /// </summary>
        public static int GetEnemyCost(this GameObject enemyPrefab, int defaultCost = 10)
        {
            if (enemyPrefab == null) return defaultCost;

            var poolableEnemy = enemyPrefab.GetComponent<IPoolableEnemy>();
            return poolableEnemy != null ? poolableEnemy.Cost : defaultCost;
        }

        /// <summary>
        /// Safely calls OnPoolSpawn if the enemy implements IPoolableEnemy.
        /// </summary>
        public static void SafePoolSpawn(this GameObject enemyInstance)
        {
            if (enemyInstance == null) return;

            var poolableEnemy = enemyInstance.GetComponent<IPoolableEnemy>();
            poolableEnemy?.OnPoolSpawn();
        }

        /// <summary>
        /// Safely calls OnPoolDespawn if the enemy implements IPoolableEnemy.
        /// </summary>
        public static void SafePoolDespawn(this GameObject enemyInstance)
        {
            if (enemyInstance == null) return;

            var poolableEnemy = enemyInstance.GetComponent<IPoolableEnemy>();
            poolableEnemy?.OnPoolDespawn();
        }
    }
}
