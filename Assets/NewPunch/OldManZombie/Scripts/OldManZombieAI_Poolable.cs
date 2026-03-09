using UnityEngine;
using UnityEngine.AI;
using Akila.FPSFramework;
using AkilaFPS.WaveSystem;
using System.Collections;

/// <summary>
/// Simple Zombie AI with IPoolableEnemy for object pooling.
/// Implements both IPoolable (old) and IPoolableEnemy (new) for compatibility.
/// Attach this to OldManZombie_URP prefab.
/// </summary>
[RequireComponent(typeof(Damageable))]
[RequireComponent(typeof(NavMeshAgent))]
public class OldManZombieAI_Poolable : MonoBehaviour, IPoolable, IPoolableEnemy
{
    #region Inspector Fields

    [Header("Pool Configuration")]
    [SerializeField] private int enemyCost = 10;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float detectionRange = 15f;

    [Header("Combat Settings")]
    [SerializeField] private int damagePerAttack = 10;
    [SerializeField] private float attackCooldown = 1.5f;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private AudioClip deathSound;

    #endregion

    #region Private Fields

    private Damageable damageable;
    private NavMeshAgent navAgent;
    private Animator animator;
    private AudioSource audioSource;
    private Collider[] hitboxes;

    private Transform player;
    private float lastAttackTime;
    private bool isAlive = true;

    // Cached animator parameter IDs (optional but recommended for performance)
    private int animWalkHash;
    private int animAttackHash;
    private int animDeadHash;

    #endregion

    #region IPoolable & IPoolableEnemy Implementation

    public int Cost => enemyCost;
    
    public GameObject GetGameObject() => gameObject;
    
    /// <summary>
    /// OLD INTERFACE: Called when spawned (IPoolable - for EnemyPoolManager).
    /// </summary>
    public void OnSpawnedFromPool(Vector3 spawnPosition, Quaternion spawnRotation, float difficultyMultiplier)
    {
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        OnPoolSpawn();
    }
    
    /// <summary>
    /// NEW INTERFACE: Called when spawned from pool (IPoolableEnemy).
    /// </summary>
    public void OnPoolSpawn()
    {
        // 1. Reset Health
        if (damageable != null)
        {
            damageable.health = damageable.maxHealth;
            damageable.DeadConfirmed = false;
            damageable.DamageSource = null;
        }

        // 2. Reset NavMesh
        if (navAgent != null)
        {
            navAgent.enabled = true;
            navAgent.isStopped = false;
            navAgent.velocity = Vector3.zero;
            navAgent.speed = moveSpeed;
            navAgent.ResetPath();
        }

        // 3. Reset Animator
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
            if (animDeadHash != 0)
                animator.SetBool(animDeadHash, false);
        }

        // 4. Re-enable Colliders
        if (hitboxes != null)
        {
            foreach (var col in hitboxes)
            {
                if (col != null)
                    col.enabled = true;
            }
        }

        // 5. Reset State
        isAlive = true;
        lastAttackTime = 0f;
        enabled = true;

        // 6. Find Player
        FindPlayer();

        gameObject.SetActive(true);

        Debug.Log($"[Pool] {name} spawned with {damageable?.health}HP");
    }

    /// <summary>
    /// NEW INTERFACE: Called when returned to pool (IPoolableEnemy).
    /// </summary>
    public void OnPoolDespawn()
    {
        isAlive = false;

        // Disable NavMesh (saves CPU)
        if (navAgent != null && navAgent.enabled)
        {
            navAgent.isStopped = true;
            navAgent.velocity = Vector3.zero;
            navAgent.enabled = false;
        }

        // Stop coroutines
        StopAllCoroutines();

        // Stop audio
        if (audioSource != null)
            audioSource.Stop();

        // Disable script
        enabled = false;

        gameObject.SetActive(false);

        Debug.Log($"[Pool] {name} despawned");
    }
    
    /// <summary>
    /// OLD INTERFACE: Called when returned to pool (IPoolable - for EnemyPoolManager).
    /// </summary>
    public void OnReturnedToPool()
    {
        OnPoolDespawn();
    }

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        // Get references
        damageable = GetComponent<Damageable>();
        navAgent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        audioSource = GetComponent<AudioSource>();
        hitboxes = GetComponentsInChildren<Collider>();

        // Cache animator hashes
        if (animator != null)
        {
            animWalkHash = Animator.StringToHash("Walk");
            animAttackHash = Animator.StringToHash("Attack");
            animDeadHash = Animator.StringToHash("Dead");
        }

        // Subscribe to death event
        if (damageable != null)
        {
            damageable.onDeath.AddListener(OnDeath);
        }
    }

    private void OnDestroy()
    {
        // Unsubscribe
        if (damageable != null)
        {
            damageable.onDeath.RemoveListener(OnDeath);
        }
    }

    private void Update()
    {
        if (!isAlive || player == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Attack if in range
        if (distanceToPlayer <= attackRange)
        {
            navAgent.isStopped = true;
            TryAttack();
        }
        // Chase player if in detection range
        else if (distanceToPlayer <= detectionRange)
        {
            navAgent.isStopped = false;
            navAgent.SetDestination(player.position);

            if (animator != null && animWalkHash != 0)
                animator.SetBool(animWalkHash, true);
        }
        else
        {
            navAgent.isStopped = true;
            if (animator != null && animWalkHash != 0)
                animator.SetBool(animWalkHash, false);
        }
    }

    #endregion

    #region Combat

    private void TryAttack()
    {
        if (Time.time - lastAttackTime < attackCooldown)
            return;

        lastAttackTime = Time.time;

        // Trigger attack animation
        if (animator != null && animAttackHash != 0)
        {
            animator.SetTrigger(animAttackHash);
        }

        // Play attack sound
        if (audioSource != null && attackSound != null)
        {
            audioSource.PlayOneShot(attackSound);
        }

        // Deal damage to player (simplified - you may need to raycast or use trigger)
        var playerDamageable = player.GetComponent<Damageable>();
        if (playerDamageable != null)
        {
            playerDamageable.Damage(damagePerAttack, gameObject);
        }

        Debug.Log($"[Zombie] {name} attacked player for {damagePerAttack} damage");
    }

    private void OnDeath()
    {
        if (!isAlive)
            return;

        isAlive = false;

        Debug.Log($"[Zombie] {name} died!");

        // Notify economy system (optional - if economy exists)
        GameEvents.OnEnemyRewardEarned?.Invoke(10); // 10 gold reward

        // Mark as dead
        if (damageable != null)
        {
            damageable.DeadConfirmed = true;
            damageable.health = 0;
        }

        // Stop movement
        if (navAgent != null && navAgent.enabled)
        {
            navAgent.isStopped = true;
            navAgent.velocity = Vector3.zero;
        }

        // Play death animation
        if (animator != null && animDeadHash != 0)
        {
            animator.SetBool(animDeadHash, true);
        }

        // Play death sound
        if (audioSource != null && deathSound != null)
        {
            audioSource.PlayOneShot(deathSound);
        }

        // Return to pool after delay
        StartCoroutine(ReturnToPoolAfterDelay(2f));
    }

    private IEnumerator ReturnToPoolAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (!gameObject.activeInHierarchy)
            yield break;

        OnPoolDespawn();
    }

    #endregion

    #region Helpers

    private void FindPlayer()
    {
        // Try to find player by tag
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        else
        {
            Debug.LogWarning($"[Zombie] {name} cannot find Player! Make sure player has 'Player' tag.");
        }
    }

    #endregion

    #region Debug Gizmos

    private void OnDrawGizmosSelected()
    {
        // Attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Detection range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }

    #endregion
}
