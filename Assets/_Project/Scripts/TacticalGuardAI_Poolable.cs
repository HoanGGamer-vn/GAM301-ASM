using UnityEngine;
using UnityEngine.AI;
using AkilaFPS.WaveSystem;

/// <summary>
/// Poolable version of TacticalGuardAI.
/// Implements both IPoolable (old) and IPoolableEnemy (new) for backward compatibility.
/// Use this instead of the original TacticalGuardAI for wave-based enemies.
/// </summary>
public class TacticalGuardAI_Poolable : MonoBehaviour, IPoolable, IPoolableEnemy
{
    #region Enums
    public enum AIState
    {
        Idle,           // Standing still
        Wander,         // Walking around randomly
        Chase,          // Running toward player
        Attack          // Melee attacking player
    }
    #endregion

    #region Serializable Classes
    [System.Serializable]
    public class AnimationParameters
    {
        [Tooltip("Main state parameter name (Int: 0=Idle, 1=Walk, 2=Run, 3=Attack)")]
        public string StateParam = "State";
        
        [Tooltip("Attack trigger parameter (optional - for triggering attack animation)")]
        public string AttackTrigger = "Attack";
        
        [Header("State Values")]
        [Tooltip("State value for Idle animation")]
        public int IdleState = 0;
        
        [Tooltip("State value for Walking animation")]
        public int WalkState = 1;
        
        [Tooltip("State value for Running animation")]
        public int RunState = 2;
        
        [Tooltip("State value for Attacking animation")]
        public int AttackState = 3;
    }
    #endregion

    #region Inspector Fields
    [Header("Core Components")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform player;
    [SerializeField] private Akila.FPSFramework.Damageable damageable;

    [Header("Health System")]
    [Tooltip("Base max health (will be scaled by difficulty)")]
    [SerializeField] private float baseMaxHealth = 100f;

    [Header("Pool Configuration")]
    [Tooltip("Budget cost of this enemy type for wave system")]
    [SerializeField] private int enemyCost = 40;

    [Header("Animation Settings")]
    [SerializeField] private AnimationParameters animParams = new AnimationParameters();

    [Header("Wander Settings")]
    [SerializeField] private float wanderRadius = 10f;
    [SerializeField] private float wanderSpeed = 1.5f;
    [SerializeField] private float idleDurationMin = 1f;
    [SerializeField] private float idleDurationMax = 3f;
    [SerializeField] private float waypointReachedDistance = 1.5f;

    [Header("Detection Settings")]
    [SerializeField] private float detectionRange = 15f;
    [SerializeField] private float fieldOfViewAngle = 110f;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float detectionCheckRate = 0.2f;

    [Header("Chase Settings")]
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private float loseTargetDistance = 25f;
    [SerializeField] private float loseTargetTime = 3f;

    [Header("Melee Attack Settings")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private int baseDamagePerAttack = 15;

    [Header("Spawn Settings")]
    [SerializeField] private bool returnToSpawnWhenIdle = false;

    [Header("Debug")]
    [SerializeField] private bool showDebugGizmos = false;
    [SerializeField] private bool showDebugLogs = false;
    #endregion

    #region Private Variables - Combat Stats
    private int damagePerAttack;
    private float currentDifficultyMultiplier = 1f;
    #endregion

    #region Private Variables - AI State
    private AIState currentState;
    private Vector3 spawnPoint;
    private Vector3 currentWanderTarget;
    
    private float idleTimer = 0f;
    private float currentIdleDuration = 0f;
    
    private float loseTargetTimer = 0f;
    
    private float lastAttackTime = 0f;
    private float detectionTimer = 0f;
    
    private Akila.FPSFramework.Damageable playerDamageable;
    private Collider lastHitCollider;
    #endregion

    #region Pooling Variables
    private WaveManager waveManager;
    private bool isAlive = true;
    private Vector3 lastSpawnPosition;
    private Quaternion lastSpawnRotation;
    private float lastDifficultyMultiplier = 1f;
    #endregion

    #region Unity Lifecycle
    void Awake()
    {
        // Validate components
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponent<Animator>();
        if (damageable == null) damageable = GetComponent<Akila.FPSFramework.Damageable>();

        if (agent == null)
        {
            Debug.LogError("[TacticalGuardAI_Poolable] NavMeshAgent component is missing!");
            enabled = false;
            return;
        }

        if (damageable == null)
        {
            Debug.LogError("[TacticalGuardAI_Poolable] Damageable component is missing! Add Akila FPS Framework Damageable component.");
            enabled = false;
            return;
        }

        // Subscribe to Damageable death event
        // Note: This will also be called in OnSpawnedFromPool to ensure it's always subscribed
        EnsureDamageableEventSubscribed();
    }
    
    /// <summary>
    /// Ensures the onDeath event is properly subscribed.
    /// Call this in both Awake and OnSpawnedFromPool to be safe.
    /// </summary>
    private void EnsureDamageableEventSubscribed()
    {
        if (damageable != null)
        {
            // Remove first to prevent duplicate subscriptions
            damageable.onDeath.RemoveListener(OnDeath);
            // Re-add the listener
            damageable.onDeath.AddListener(OnDeath);
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        if (damageable != null)
        {
            damageable.onDeath.RemoveListener(OnDeath);
        }
    }

    void Update()
    {
        // Safety checks
        if (!isAlive || damageable == null || damageable.DeadConfirmed)
        {
            return;
        }
        
        // CRITICAL: Force death if health <= 0 but OnDeath wasn't called
        // This prevents "zombie zombies" that operate with negative health
        if (damageable.health <= 0 && isAlive)
        {
            Debug.LogWarning($"[TacticalGuardAI_Poolable] Enemy has {damageable.health} HP but still alive! Force calling OnDeath().");
            OnDeath();
            return;
        }

        detectionTimer += Time.deltaTime;
        
        // Periodic detection check (optimized)
        if (detectionTimer >= detectionCheckRate)
        {
            detectionTimer = 0f;
            CheckForPlayer();
        }

        // Execute current state behavior
        ExecuteStateBehavior();
    }
    #endregion

    #region IPoolable & IPoolableEnemy Implementation
    
    /// <summary>
    /// Budget cost of this enemy type (IPoolableEnemy).
    /// </summary>
    public int Cost => enemyCost;
    
    /// <summary>
    /// Returns the GameObject (IPoolable requirement).
    /// </summary>
    public GameObject GetGameObject() => gameObject;
    
    /// <summary>
    /// Called when enemy is spawned from pool.
    /// CRITICAL: Reset ALL state here!
    /// Note: Call SetSpawnParameters() before calling this method.
    /// </summary>
    public void OnPoolSpawn()
    {
        // Use stored spawn parameters (set via SetSpawnParameters)
        Vector3 spawnPosition = lastSpawnPosition;
        Quaternion spawnRotation = lastSpawnRotation;
        float difficultyMultiplier = lastDifficultyMultiplier;
        
        // Set position and rotation
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        spawnPoint = spawnPosition;

        // Apply difficulty multiplier
        currentDifficultyMultiplier = difficultyMultiplier;
        damagePerAttack = Mathf.RoundToInt(baseDamagePerAttack * difficultyMultiplier);

        // CRITICAL: Reset Damageable FIRST (before other components)
        ResetDamageableComponent(difficultyMultiplier);
        
        // CRITICAL: Reset ZombieTargetAdapter for tower targeting
        ResetTargetAdapter();
        
        // CRITICAL: Re-enable all colliders (they may be disabled on death)
        ResetColliders();
        
        // CRITICAL: Reset Rigidbody if present (velocity, constraints, etc.)
        ResetRigidbody();
        
        // CRITICAL: Re-subscribe to death event (may be lost on reset)
        EnsureDamageableEventSubscribed();

        // Reset state
        isAlive = true;
        loseTargetTimer = 0f;
        detectionTimer = 0f;
        lastAttackTime = 0f;
        lastHitCollider = null;

        // Find player if not assigned
        if (player == null)
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
                playerDamageable = player.GetComponent<Akila.FPSFramework.Damageable>();
            }
        }

        // Find WaveManager
        if (waveManager == null)
        {
            waveManager = FindFirstObjectByType<WaveManager>();
        }

        // Enable NavMeshAgent - MUST find NavMesh position FIRST!
        if (agent != null)
        {
            // Start with agent disabled
            agent.enabled = false;
            
            // Find nearest valid NavMesh position BEFORE enabling agent
            Vector3 validPosition = spawnPosition;
            if (UnityEngine.AI.NavMesh.SamplePosition(spawnPosition, out UnityEngine.AI.NavMeshHit hit, 10f, UnityEngine.AI.NavMesh.AllAreas))
            {
                validPosition = hit.position;
                if (Vector3.Distance(spawnPosition, validPosition) > 0.5f)
                {
                    LogDebug($"Adjusted spawn position from {spawnPosition} to NavMesh point {validPosition}");
                }
            }
            else
            {
                Debug.LogError($"No NavMesh found within 10 units of spawn point {spawnPosition}! Enemy will not move correctly.");
            }
            
            // Set transform to valid NavMesh position
            transform.position = validPosition;
            transform.rotation = spawnRotation;
            
            // NOW enable agent (it will be placed on NavMesh)
            agent.enabled = true;
            
            // Verify agent is on NavMesh before resuming
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.Warp(validPosition); // Ensure exact position
                
                // CRITICAL: Clear any leftover velocity from previous life
                agent.velocity = Vector3.zero;
                agent.ResetPath();
                
                // Reset movement properties
                agent.isStopped = false; // Safe to resume
                agent.updateRotation = true;
                agent.updatePosition = true;
            }
            else
            {
                Debug.LogError($"NavMeshAgent failed to initialize at {validPosition}. Check NavMesh baking.");
            }
        }

        // Start with idle state
        SwitchState(AIState.Idle);
        currentIdleDuration = Random.Range(idleDurationMin, idleDurationMax);
        
        // CRITICAL: Ensure this script is enabled
        enabled = true;

        LogDebug($"Enemy spawned at: {spawnPosition} with {damageable.health}HP (Difficulty: {difficultyMultiplier:F1}x), DeadConfirmed={damageable.DeadConfirmed}");
    }

    /// <summary>
    /// Called when enemy is returned to pool.
    /// CRITICAL: Disable expensive components!
    /// </summary>
    public void OnPoolDespawn()
    {
        isAlive = false;
        
        // CRITICAL: Reset ZombieTargetAdapter before disabling
        ResetTargetAdapter();
        
        // CRITICAL: Disable this script to stop Update() from running
        enabled = false;

        // Stop NavMeshAgent properly - check enabled to avoid warnings
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero; // CRITICAL: Clear velocity
        }
        
        // Disable agent AFTER stopping it
        if (agent != null)
        {
            agent.enabled = false;
        }

        // Reset animations
        ResetAllAnimations();
        
        // Reset combat state
        lastHitCollider = null;
        loseTargetTimer = 0f;
        detectionTimer = 0f;
        lastAttackTime = 0f;

        LogDebug("Enemy returned to pool");
    }
    
    /// <summary>
    /// Public method to set spawn parameters before calling OnPoolSpawn().
    /// Called by WaveManager or other spawn systems.
    /// </summary>
    public void SetSpawnParameters(Vector3 position, Quaternion rotation, float difficultyMultiplier = 1f)
    {
        lastSpawnPosition = position;
        lastSpawnRotation = rotation;
        lastDifficultyMultiplier = difficultyMultiplier;
    }
    
    /// <summary>
    /// OLD INTERFACE: Called when spawned from pool (IPoolable).
    /// This is for backward compatibility with EnemyPoolManager.
    /// </summary>
    public void OnSpawnedFromPool(Vector3 spawnPosition, Quaternion spawnRotation, float difficultyMultiplier)
    {
        // Store parameters and call new interface method
        SetSpawnParameters(spawnPosition, spawnRotation, difficultyMultiplier);
        OnPoolSpawn();
    }
    
    /// <summary>
    /// OLD INTERFACE: Called when returned to pool (IPoolable).
    /// This is for backward compatibility with EnemyPoolManager.
    /// </summary>
    public void OnReturnedToPool()
    {
        OnPoolDespawn();
    }

    #endregion

    #region Health & Death (Using Akila Framework)

    /// <summary>
    /// Called by Damageable component when enemy dies.
    /// This is subscribed to damageable.onDeath event.
    /// </summary>
    private void OnDeath()
    {
        if (!isAlive)
        {
            LogDebug("OnDeath called but enemy already dead. Ignoring.");
            return;
        }

        isAlive = false;
        LogDebug($"Enemy died! (Health: {damageable.health}, DeadConfirmed: {damageable.DeadConfirmed})");

        // ✅ Broadcast reward to economy system (10 gold per kill)
        GameEvents.OnEnemyRewardEarned?.Invoke(10);

        // CRITICAL: Mark damageable as dead to prevent further damage
        if (damageable != null)
        {
            damageable.DeadConfirmed = true;
            damageable.health = 0; // Clamp to 0, never negative
        }
        
        // Stop movement immediately
        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        // CRITICAL: Notify WaveManager that this enemy died → triggers victory check
        waveManager?.NotifyEnemyDied(this);

        // Return to pool after delay (simulating ragdoll/death animation)
        StartCoroutine(ReturnToPoolAfterDelay(2f));

        // Note: Death effects, ragdoll, etc. are handled by Damageable component
    }
    
    /// <summary>
    /// Returns enemy to pool after a delay.
    /// </summary>
    private System.Collections.IEnumerator ReturnToPoolAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (!gameObject.activeInHierarchy)
            yield break;
        
        // Call the despawn method to cleanup
        OnPoolDespawn();
    }

    #endregion

    #region State Machine
    void SwitchState(AIState newState)
    {
        if (currentState == newState) return;

        // Exit previous state
        OnStateExit(currentState);

        // Update state
        AIState previousState = currentState;
        currentState = newState;

        // Enter new state
        OnStateEnter(newState);

        LogDebug($"State: {previousState} → {newState}");
    }

    void OnStateEnter(AIState state)
    {
        switch (state)
        {
            case AIState.Idle:
                agent.isStopped = true;
                idleTimer = 0f;
                SetAnimationState(animParams.IdleState);
                break;

            case AIState.Wander:
                agent.speed = wanderSpeed;
                agent.isStopped = false;
                SetRandomWanderTarget();
                SetAnimationState(animParams.WalkState);
                break;

            case AIState.Chase:
                agent.speed = chaseSpeed;
                agent.isStopped = false;
                loseTargetTimer = 0f;
                SetAnimationState(animParams.RunState);
                break;

            case AIState.Attack:
                // Stop movement and set animation state to attack stance
                agent.isStopped = true;
                SetAnimationState(animParams.AttackState);
                // Note: TriggerAttackAnimation() is called in AttackBehavior() when cooldown allows
                break;
        }
    }

    void OnStateExit(AIState state)
    {
        if (state == AIState.Attack || state == AIState.Idle)
        {
            agent.isStopped = false;
        }
    }

    void ExecuteStateBehavior()
    {
        switch (currentState)
        {
            case AIState.Idle:
                IdleBehavior();
                break;
            case AIState.Wander:
                WanderBehavior();
                break;
            case AIState.Chase:
                ChaseBehavior();
                break;
            case AIState.Attack:
                AttackBehavior();
                break;
        }
    }
    #endregion

    #region State Behaviors
    void IdleBehavior()
    {
        idleTimer += Time.deltaTime;
        transform.Rotate(Vector3.up, Random.Range(-20f, 20f) * Time.deltaTime);

        if (idleTimer >= currentIdleDuration)
        {
            SwitchState(AIState.Wander);
        }
    }

    void WanderBehavior()
    {
        if (!agent.pathPending && agent.remainingDistance <= waypointReachedDistance)
        {
            currentIdleDuration = Random.Range(idleDurationMin, idleDurationMax);
            SwitchState(AIState.Idle);
            LogDebug("Reached wander target. Taking a break.");
        }
    }

    void ChaseBehavior()
    {

        if (player == null)
        {
            SwitchState(AIState.Wander);
            return;
        }

        bool canSeePlayer = IsPlayerVisible();
        float distance = Vector3.Distance(transform.position, player.position);

        if (!canSeePlayer || distance > loseTargetDistance)
        {
            loseTargetTimer += Time.deltaTime;
            
            if (loseTargetTimer >= loseTargetTime)
            {
                LogDebug("Lost sight of player. Returning to wander.");
                SwitchState(AIState.Wander);
                return;
            }
        }
        else
        {
            loseTargetTimer = 0f;
        }

        agent.SetDestination(player.position);

        if (distance <= attackRange)
        {
            SwitchState(AIState.Attack);
        }
    }

    void AttackBehavior()
    {
        if (player == null)
        {
            SwitchState(AIState.Wander);
            return;
        }

        // Face the player
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        directionToPlayer.y = 0;
        if (directionToPlayer != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToPlayer);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 8f);
        }

        // Attack cooldown - only attack when timer allows
        if (Time.time >= lastAttackTime + attackCooldown)
        {
            PerformAttack();
            TriggerAttackAnimation(); // Trigger attack animation AFTER dealing damage
            lastAttackTime = Time.time;
        }

        // Check if player moved out of range
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > attackRange * 1.3f)
        {
            SwitchState(AIState.Chase);
        }
    }
    #endregion

    #region Wander Logic
    void SetRandomWanderTarget()
    {
        Vector3 centerPoint = returnToSpawnWhenIdle ? spawnPoint : transform.position;
        currentWanderTarget = GetRandomPointOnNavMesh(centerPoint, wanderRadius);
        
        if (currentWanderTarget != Vector3.zero)
        {
            agent.SetDestination(currentWanderTarget);
            LogDebug($"Wandering to: {currentWanderTarget}");
        }
        else
        {
            SwitchState(AIState.Idle);
        }
    }

    Vector3 GetRandomPointOnNavMesh(Vector3 center, float radius)
    {
        Vector3 randomDirection = Random.insideUnitSphere * radius;
        randomDirection += center;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, radius, NavMesh.AllAreas))
        {
            return hit.position;
        }

        return Vector3.zero;
    }
    #endregion

    #region Detection
    void CheckForPlayer()
    {
        if (currentState == AIState.Attack) return;

        bool playerDetected = IsPlayerVisible();

        if (playerDetected)
        {
            if (currentState != AIState.Chase)
            {
                SwitchState(AIState.Chase);
            }
        }
    }

    bool IsPlayerVisible()
    {
        if (player == null) return false;

        Vector3 directionToPlayer = player.position - transform.position;
        float distance = directionToPlayer.magnitude;

        if (distance > detectionRange) return false;

        float angle = Vector3.Angle(transform.forward, directionToPlayer);
        if (angle > fieldOfViewAngle / 2f) return false;

        Vector3 rayStart = transform.position + Vector3.up * 1.5f;
        Vector3 playerCenter = player.position + Vector3.up * 1f;

        if (Physics.Raycast(rayStart, (playerCenter - rayStart).normalized, distance, obstacleMask))
        {
            return false;
        }

        return true;
    }
    #endregion

    #region Combat
    void PerformAttack()
    {
        // Safety checks - don't attack if dead or dying
        if (!isAlive || damageable == null || damageable.health <= 0 || damageable.DeadConfirmed)
        {
            LogDebug("Cannot attack - enemy is dead or dying");
            return;
        }
        
        if (player == null) return;
        
        LogDebug($"Attacking player! Damage: {damagePerAttack} (×{currentDifficultyMultiplier:F1})");

        Collider hitCollider = DetectHitCollider(player);
        lastHitCollider = hitCollider;

        DealDamageToPlayer(damagePerAttack, hitCollider);
    }

    Collider DetectHitCollider(Transform target)
    {
        Vector3 rayStart = transform.position + Vector3.up * 1.5f;
        Vector3 targetCenter = target.position + Vector3.up * 1f;
        Vector3 direction = (targetCenter - rayStart).normalized;
        float distance = Vector3.Distance(rayStart, targetCenter) + 1f;

        if (Physics.Raycast(rayStart, direction, out RaycastHit hit, distance))
        {
            if (hit.transform.IsChildOf(target.parent ?? target))
            {
                LogDebug($"Raycast hit: {hit.collider.name}");
                return hit.collider;
            }
        }

        if (Physics.SphereCast(rayStart, 0.5f, direction, out RaycastHit sphereHit, distance))
        {
            if (sphereHit.transform.IsChildOf(target.parent ?? target))
            {
                LogDebug($"SphereCast hit: {sphereHit.collider.name}");
                return sphereHit.collider;
            }
        }

        LogDebug("No collider hit - will apply base damage");
        return null;
    }

    void DealDamageToPlayer(int damage, Collider hitCollider = null)
    {
        if (playerDamageable == null)
        {
            LogDebug("Player Damageable component not found!");
            return;
        }

        float finalDamage = damage;
        string hitBodyPart = "Body";

        if (hitCollider != null)
        {
            Akila.FPSFramework.IDamageablePart damageablePart = hitCollider.GetComponent<Akila.FPSFramework.IDamageablePart>();
            
            if (damageablePart != null)
            {
                float multiplier = damageablePart.damageMultipler;
                finalDamage = damage * multiplier;
                hitBodyPart = damageablePart.bone.ToString();
                
                LogDebug($"Hit {hitBodyPart}! Damage Multiplier: ×{multiplier}");
            }
        }

        playerDamageable.Damage(finalDamage, gameObject);
        
        LogDebug($"Dealt {finalDamage} damage to {hitBodyPart}. Player health: {playerDamageable.health}");
        
        if (playerDamageable.DeadConfirmed)
        {
            LogDebug("Player died from attack!");
        }
    }
    #endregion

    #region Animation
    /// <summary>
    /// Sets the main animation state using Int parameter.
    /// Much cleaner than using multiple Bool parameters.
    /// </summary>
    void SetAnimationState(int stateValue)
    {
        if (animator == null) return;

        if (HasAnimatorParameter(animParams.StateParam))
        {
            animator.SetInteger(animParams.StateParam, stateValue);
            LogDebug($"Animation State: {stateValue}");
        }
    }

    /// <summary>
    /// Triggers attack animation (optional - for one-shot attacks).
    /// </summary>
    void TriggerAttackAnimation()
    {
        if (animator == null) return;

        if (HasAnimatorParameter(animParams.AttackTrigger))
        {
            animator.SetTrigger(animParams.AttackTrigger);
        }
    }

    /// <summary>
    /// Resets animator to idle state when returning to pool.
    /// </summary>
    void ResetAllAnimations()
    {
        if (animator == null) return;

        // Reset to idle state
        if (HasAnimatorParameter(animParams.StateParam))
        {
            animator.SetInteger(animParams.StateParam, animParams.IdleState);
        }

        // Reset all triggers
        if (HasAnimatorParameter(animParams.AttackTrigger))
        {
            animator.ResetTrigger(animParams.AttackTrigger);
        }
    }

    bool HasAnimatorParameter(string paramName)
    {
        if (animator == null || string.IsNullOrEmpty(paramName)) return false;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName)
                return true;
        }

        return false;
    }
    #endregion

    #region Debug
    void LogDebug(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log($"[TacticalGuardAI_Poolable] {message}");
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;

        Vector3 position = Application.isPlaying ? spawnPoint : transform.position;

        Gizmos.color = Color.cyan;
        DrawWireCircle(position, wanderRadius, 32);

        Gizmos.color = Color.green;
        Gizmos.DrawSphere(position, 0.5f);
        Gizmos.DrawLine(position, position + Vector3.up * 2f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.blue;
        Vector3 leftBoundary = Quaternion.Euler(0, -fieldOfViewAngle / 2f, 0) * transform.forward * detectionRange;
        Vector3 rightBoundary = Quaternion.Euler(0, fieldOfViewAngle / 2f, 0) * transform.forward * detectionRange;
        Gizmos.DrawLine(transform.position, transform.position + leftBoundary);
        Gizmos.DrawLine(transform.position, transform.position + rightBoundary);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (Application.isPlaying && currentState == AIState.Wander)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawSphere(currentWanderTarget, 0.3f);
            Gizmos.DrawLine(transform.position, currentWanderTarget);
        }
    }

    void DrawWireCircle(Vector3 center, float radius, int segments)
    {
        float angleStep = 360f / segments;
        Vector3 prevPoint = center + new Vector3(radius, 0, 0);

        for (int i = 1; i <= segments; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 newPoint = center + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
            Gizmos.DrawLine(prevPoint, newPoint);
            prevPoint = newPoint;
        }
    }
    #endregion

    #region Pooling Helper Methods
    /// <summary>
    /// Fully resets the Damageable component for object pooling.
    /// MUST be called FIRST before other resets.
    /// </summary>
    private void ResetDamageableComponent(float difficultyMultiplier)
    {
        if (damageable == null) return;
        
        // Calculate scaled health
        float scaledHealth = baseMaxHealth * difficultyMultiplier;
        
        // CRITICAL: Reset in this exact order
        damageable.DeadConfirmed = false;           // 1. Mark as alive
        damageable.health = scaledHealth;           // 2. Set current health
        damageable.maxHealth = scaledHealth;        // 3. Set max health
        
        // CRITICAL FIX: Reset internal Damageable fields using reflection
        // This fixes the "previousHealth" issue that prevents death detection
        var damageableType = damageable.GetType();
        
        // Reset previousHealth (private field in Akila's Damageable)
        var previousHealthField = damageableType.GetField("previousHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (previousHealthField != null)
        {
            previousHealthField.SetValue(damageable, scaledHealth);
            LogDebug("Reset previousHealth field");
        }
        
        // Reset died flag
        var diedField = damageableType.GetField("died", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (diedField != null)
        {
            diedField.SetValue(damageable, false);
            LogDebug("Reset died flag");
        }
        
        // Reset initialized flag
        var initializedField = damageableType.GetField("initialized", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (initializedField != null)
        {
            initializedField.SetValue(damageable, false);
            LogDebug("Reset initialized flag");
        }
        
        // Configure pooling settings
        damageable.destroyOnDeath = false;          // Don't destroy on death
        damageable.autoHeal = false;                // No auto heal for enemies
        damageable.type = Akila.FPSFramework.DamagableType.Other;
        damageable.isDamagableDisabled = false;     // Ensure damage is enabled
        
        // Enable the Damageable component (it may be disabled)
        if (damageable is Behaviour behaviour)
        {
            behaviour.enabled = true;
        }
        
        LogDebug($"Damageable reset: {damageable.health}/{damageable.maxHealth} HP, DeadConfirmed={damageable.DeadConfirmed}");
    }
    
    /// <summary>
    /// Re-enables all colliders on this enemy and its children.
    /// CRITICAL for object pooling - colliders may be disabled on death.
    /// </summary>
    private void ResetColliders()
    {
        // Re-enable all colliders on this GameObject and children
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        foreach (var col in colliders)
        {
            if (!col.enabled)
            {
                col.enabled = true;
                LogDebug($"Re-enabled collider: {col.gameObject.name}");
            }
        }
        
        if (colliders.Length > 0)
        {
            LogDebug($"Checked {colliders.Length} collider(s)");
        }
    }
    
    /// <summary>
    /// Resets the ZombieTargetAdapter component for tower targeting.
    /// CRITICAL for object pooling - ensures towers can detect respawned zombies.
    /// </summary>
    private void ResetTargetAdapter()
    {
        ZombieTargetAdapter adapter = GetComponent<ZombieTargetAdapter>();
        if (adapter != null)
        {
            adapter.ResetForPooling();
            LogDebug("ZombieTargetAdapter reset for tower targeting");
        }
    }
    
    /// <summary>
    /// Resets Rigidbody to default state if present.
    /// Clears velocity, angular velocity, and resets constraints.
    /// </summary>
    private void ResetRigidbody()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = false; // Ensure it's not kinematic unless intentional
            LogDebug("Reset Rigidbody");
        }
    }
    #endregion
}
