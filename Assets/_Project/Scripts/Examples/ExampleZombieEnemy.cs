using UnityEngine;
using UnityEngine.AI;
using Akila.FPSFramework;
using AkilaFPS.WaveSystem;

namespace AkilaFPS.Examples
{
    /// <summary>
    /// Example implementation of IPoolableEnemy interface for a zombie enemy.
    /// This demonstrates proper pool safety with complete state reset.
    /// 
    /// COPY THIS PATTERN FOR YOUR OWN ENEMIES!
    /// </summary>
    [RequireComponent(typeof(Damageable))]
    public class ExampleZombieEnemy : MonoBehaviour, IPoolableEnemy
    {
        #region Inspector Fields

        [Header("Pool Configuration")]
        [Tooltip("Budget cost of this enemy type (used by wave system)")]
        [SerializeField] private int enemyCost = 10;

        [Header("References (Auto-assigned)")]
        [SerializeField] private Damageable damageable;
        [SerializeField] private NavMeshAgent navAgent;
        [SerializeField] private Animator animator;
        [SerializeField] private Collider[] hitboxes;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private ParticleSystem[] particleSystems;

        #endregion

        #region IPoolableEnemy Implementation

        public int Cost => enemyCost;

        /// <summary>
        /// Called when enemy is spawned from pool.
        /// CRITICAL: Reset ALL state here!
        /// </summary>
        public void OnPoolSpawn()
        {
            // 1. Reset Health System
            if (damageable != null)
            {
                damageable.health = damageable.maxHealth;
                damageable.DeadConfirmed = false;
                // Clear any damage source
                damageable.DamageSource = null;
            }

            // 2. Reset NavMesh Agent
            if (navAgent != null)
            {
                navAgent.enabled = true;
                navAgent.isStopped = false;
                navAgent.velocity = Vector3.zero;
                navAgent.ResetPath();
            }

            // 3. Reset Animator
            if (animator != null)
            {
                animator.Rebind();
                animator.Update(0f);
                // Reset any important parameters
                animator.SetBool("IsDead", false);
                animator.SetBool("IsAttacking", false);
            }

            // 4. Re-enable Colliders
            if (hitboxes != null)
            {
                foreach (var hitbox in hitboxes)
                {
                    if (hitbox != null)
                        hitbox.enabled = true;
                }
            }

            // 5. Reset Audio
            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.enabled = true;
            }

            // 6. Reset Particles
            if (particleSystems != null)
            {
                foreach (var ps in particleSystems)
                {
                    if (ps != null)
                    {
                        ps.Clear();
                        ps.Stop();
                    }
                }
            }

            // 7. Reset Custom State
            ResetCustomState();

            // 8. Re-enable GameObject
            gameObject.SetActive(true);

            Debug.Log($"[Pool] {name} spawned and reset successfully");
        }

        /// <summary>
        /// Called when enemy is returned to pool.
        /// CRITICAL: Disable expensive components!
        /// </summary>
        public void OnPoolDespawn()
        {
            // 1. Disable NavMesh (saves CPU)
            if (navAgent != null)
            {
                navAgent.isStopped = true;
                navAgent.velocity = Vector3.zero;
                navAgent.enabled = false;
            }

            // 2. Stop all coroutines
            StopAllCoroutines();

            // 3. Disable audio
            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.enabled = false;
            }

            // 4. Stop particles
            if (particleSystems != null)
            {
                foreach (var ps in particleSystems)
                {
                    if (ps != null)
                        ps.Stop();
                }
            }

            // 5. Cleanup custom state
            CleanupCustomState();

            // 6. Disable GameObject
            gameObject.SetActive(false);

            Debug.Log($"[Pool] {name} despawned and cleaned up");
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Auto-assign references
            if (damageable == null)
                damageable = GetComponent<Damageable>();
            if (navAgent == null)
                navAgent = GetComponent<NavMeshAgent>();
            if (animator == null)
                animator = GetComponent<Animator>();
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            // Find all hitbox colliders
            hitboxes = GetComponentsInChildren<Collider>();
            particleSystems = GetComponentsInChildren<ParticleSystem>();
        }

        private void OnEnable()
        {
            // Subscribe to death event
            if (damageable != null)
            {
                damageable.onDeath.AddListener(OnDeath);
            }
        }

        private void OnDisable()
        {
            // Unsubscribe from death event
            if (damageable != null)
            {
                damageable.onDeath.RemoveListener(OnDeath);
            }
        }

        #endregion

        #region Custom State Management

        // Add your custom enemy state variables here
        private float attackCooldown;
        private Transform currentTarget;
        private bool isChasing;

        /// <summary>
        /// Reset your custom state variables here
        /// </summary>
        private void ResetCustomState()
        {
            attackCooldown = 0f;
            currentTarget = null;
            isChasing = false;

            // Reset any other custom variables
            // ...
        }

        /// <summary>
        /// Cleanup references and subscriptions here
        /// </summary>
        private void CleanupCustomState()
        {
            currentTarget = null;
            
            // Remove any event subscriptions
            // ...
        }

        #endregion

        #region Death Handling

        /// <summary>
        /// Called when this enemy dies.
        /// Return to pool instead of destroying.
        /// </summary>
        private void OnDeath()
        {
            Debug.Log($"[{name}] Died - returning to pool");

            // Notify WaveManager (if you have a reference)
            // waveManager?.NotifyEnemyDied(this);

            // Return to pool after a delay
            StartCoroutine(ReturnToPoolDelayed(2f));
        }

        private System.Collections.IEnumerator ReturnToPoolDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            
            // Call the despawn method
            OnPoolDespawn();
        }

        #endregion

        #region Editor Helpers

        [ContextMenu("Test Pool Spawn")]
        private void TestPoolSpawn()
        {
            OnPoolSpawn();
        }

        [ContextMenu("Test Pool Despawn")]
        private void TestPoolDespawn()
        {
            OnPoolDespawn();
        }

        #endregion
    }
}
