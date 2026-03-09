using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class TacticalGuardAI : MonoBehaviour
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
        [Tooltip("Parameter name for Idle animation")]
        public string IdleParam = "IsIdle";
        
        [Tooltip("Parameter name for Walking animation")]
        public string WalkParam = "IsWalking";
        
        [Tooltip("Parameter name for Running/Chase animation")]
        public string RunParam = "IsRunning";
        
        [Tooltip("Parameter name for Attack animation")]
        public string AttackParam = "IsAttacking";
    }
    #endregion

    #region Inspector Fields
    [Header("Core Components")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform player;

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
    [SerializeField] private float loseTargetTime = 3f; // Time before giving up chase

    [Header("Melee Attack Settings")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private int damagePerAttack = 15;

    [Header("Spawn Settings")]
    [SerializeField] private bool returnToSpawnWhenIdle = false;

    [Header("Debug")]
    [SerializeField] private bool showDebugGizmos = false;
    [SerializeField] private bool showDebugLogs = false;
    #endregion

    #region Private Variables
    private AIState currentState;
    private Vector3 spawnPoint;
    private Vector3 currentWanderTarget;
    
    private float idleTimer = 0f;
    private float currentIdleDuration = 0f;
    
    private float loseTargetTimer = 0f;
    
    private float lastAttackTime = 0f;
    private float detectionTimer = 0f;
    
    private Akila.FPSFramework.Damageable playerDamageable;
    private Collider lastHitCollider; // Track which body part was hit
    #endregion

    #region Unity Lifecycle
    void Start()
    {
        Initialize();
    }

    void Update()
    {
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

    #region Initialization
    void Initialize()
    {
        // Validate components
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponent<Animator>();

        if (agent == null)
        {
            Debug.LogError("[TacticalGuardAI] NavMeshAgent component is missing!");
            enabled = false;
            return;
        }

        // Save spawn point
        spawnPoint = transform.position;
        
        // Get player references
        if (player != null)
        {
            playerDamageable = player.GetComponent<Akila.FPSFramework.Damageable>();
            if (playerDamageable == null)
            {
                Debug.LogWarning("[TacticalGuardAI] Player does not have Damageable component from FPS Framework!");
            }
        }
        
        // Start with idle state
        SwitchState(AIState.Idle);
        currentIdleDuration = Random.Range(idleDurationMin, idleDurationMax);

        LogDebug($"Zombie spawned at: {spawnPoint}");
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
                PlayAnimation(animParams.IdleParam);
                break;

            case AIState.Wander:
                agent.speed = wanderSpeed;
                agent.isStopped = false;
                SetRandomWanderTarget();
                PlayAnimation(animParams.WalkParam);
                break;

            case AIState.Chase:
                agent.speed = chaseSpeed;
                agent.isStopped = false;
                loseTargetTimer = 0f;
                PlayAnimation(animParams.RunParam);
                break;

            case AIState.Attack:
                agent.isStopped = true;
                PlayAnimation(animParams.AttackParam);
                break;
        }
    }

    void OnStateExit(AIState state)
    {
        // Cleanup logic when leaving a state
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

        // Slowly rotate randomly
        transform.Rotate(Vector3.up, Random.Range(-20f, 20f) * Time.deltaTime);

        // Wait for random duration, then start wandering
        if (idleTimer >= currentIdleDuration)
        {
            SwitchState(AIState.Wander);
        }
    }

    void WanderBehavior()
    {
        PlayAnimation(animParams.WalkParam);

        // Check if reached current wander target
        if (!agent.pathPending && agent.remainingDistance <= waypointReachedDistance)
        {
            // Reached target, go idle for a bit
            currentIdleDuration = Random.Range(idleDurationMin, idleDurationMax);
            SwitchState(AIState.Idle);
            LogDebug("Reached wander target. Taking a break.");
        }
    }

    void ChaseBehavior()
    {
        PlayAnimation(animParams.RunParam);

        if (player == null)
        {
            SwitchState(AIState.Wander);
            return;
        }

        // Check if player is still visible
        bool canSeePlayer = IsPlayerVisible();
        float distance = Vector3.Distance(transform.position, player.position);

        if (!canSeePlayer || distance > loseTargetDistance)
        {
            // Can't see player or too far, increment lose target timer
            loseTargetTimer += Time.deltaTime;
            
            if (loseTargetTimer >= loseTargetTime)
            {
                // Lost player, go back to wandering
                LogDebug("Lost sight of player. Returning to wander.");
                SwitchState(AIState.Wander);
                return;
            }
        }
        else
        {
            // Can see player, reset timer
            loseTargetTimer = 0f;
        }

        // Keep chasing
        agent.SetDestination(player.position);

        // Check if close enough to attack
        if (distance <= attackRange)
        {
            SwitchState(AIState.Attack);
        }
    }

    void AttackBehavior()
    {
        PlayAnimation(animParams.AttackParam);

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

        // Attack cooldown
        if (Time.time >= lastAttackTime + attackCooldown)
        {
            PerformAttack();
            lastAttackTime = Time.time;
        }

        // Check if player moved out of range
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > attackRange * 1.3f)
        {
            // Player moved away, chase again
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
            LogDebug($"Zombie wandering to: {currentWanderTarget}");
        }
        else
        {
            // Couldn't find valid point, just idle
            SwitchState(AIState.Idle);
        }
    }

    Vector3 GetRandomPointOnNavMesh(Vector3 center, float radius)
    {
        // Generate random point in circle
        Vector3 randomDirection = Random.insideUnitSphere * radius;
        randomDirection += center;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, radius, NavMesh.AllAreas))
        {
            return hit.position;
        }

        return Vector3.zero; // Failed to find valid point
    }
    #endregion

    #region Detection
    void CheckForPlayer()
    {
        // Don't interrupt attack state
        if (currentState == AIState.Attack) return;

        bool playerDetected = IsPlayerVisible();

        if (playerDetected)
        {
            // Priority: Immediately chase if player detected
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

        // Distance check
        if (distance > detectionRange) return false;

        // Field of view check
        float angle = Vector3.Angle(transform.forward, directionToPlayer);
        if (angle > fieldOfViewAngle / 2f) return false;

        // Line of sight check (no obstacles)
        Vector3 rayStart = transform.position + Vector3.up * 1.5f; // Eye level
        Vector3 playerCenter = player.position + Vector3.up * 1f;

        if (Physics.Raycast(rayStart, (playerCenter - rayStart).normalized, distance, obstacleMask))
        {
            return false; // Obstacle blocking view
        }

        return true;
    }
    #endregion

    #region Combat
    void PerformAttack()
    {
        if (player == null) return;
        
        LogDebug($"Attacking player! Base Damage: {damagePerAttack}");

        // Detect which body part was hit using raycast
        Collider hitCollider = DetectHitCollider(player);
        lastHitCollider = hitCollider;

        // Deal damage to player
        DealDamageToPlayer(damagePerAttack, hitCollider);
    }

    /// <summary>
    /// Raycast to detect which body part collider was hit
    /// </summary>
    Collider DetectHitCollider(Transform target)
    {
        Vector3 rayStart = transform.position + Vector3.up * 1.5f; // Melee height (eye level)
        Vector3 targetCenter = target.position + Vector3.up * 1f;
        Vector3 direction = (targetCenter - rayStart).normalized;
        float distance = Vector3.Distance(rayStart, targetCenter) + 1f;

        // First try: Raycast for precise hit detection
        if (Physics.Raycast(rayStart, direction, out RaycastHit hit, distance))
        {
            // Check if hit part belongs to player
            if (hit.transform.IsChildOf(target.parent ?? target))
            {
                LogDebug($"Raycast hit: {hit.collider.name}");
                return hit.collider;
            }
        }

        // Second try: SphereCast for larger hit area (more forgiving)
        if (Physics.SphereCast(rayStart, 0.5f, direction, out RaycastHit sphereHit, distance))
        {
            if (sphereHit.transform.IsChildOf(target.parent ?? target))
            {
                LogDebug($"SphereCast hit: {sphereHit.collider.name}");
                return sphereHit.collider;
            }
        }

        LogDebug("No collider hit - will apply base damage");
        return null; // No specific collider hit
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

        // Detect body part using DamageablePart from Akila Framework
        if (hitCollider != null)
        {
            Akila.FPSFramework.IDamageablePart damageablePart = hitCollider.GetComponent<Akila.FPSFramework.IDamageablePart>();
            
            if (damageablePart != null)
            {
                // Apply damage multiplier from DamageablePart
                float multiplier = damageablePart.damageMultipler;
                finalDamage = damage * multiplier;
                hitBodyPart = damageablePart.bone.ToString();
                
                LogDebug($"Hit {hitBodyPart}! Damage Multiplier: ×{multiplier}");
            }
        }

        // Deal damage using Damageable API from FPS Framework
        playerDamageable.Damage(finalDamage, gameObject);
        
        LogDebug($"Dealt {finalDamage} damage to {hitBodyPart}. Player health: {playerDamageable.health}/{playerDamageable.maxHealth}");
        
        // Check if player died
        if (playerDamageable.health <= 0)
        {
            LogDebug("Player died from attack!");
        }
    }
    #endregion

    #region Animation
    void PlayAnimation(string paramName)
    {
        if (animator == null || string.IsNullOrEmpty(paramName)) return;

        // Reset all animation bools
        ResetAllAnimations();

        // Set the target animation
        if (HasAnimatorParameter(paramName))
        {
            animator.SetBool(paramName, true);
        }
    }

    void ResetAllAnimations()
    {
        if (animator == null) return;

        if (HasAnimatorParameter(animParams.IdleParam))
            animator.SetBool(animParams.IdleParam, false);
        
        if (HasAnimatorParameter(animParams.WalkParam))
            animator.SetBool(animParams.WalkParam, false);
        
        if (HasAnimatorParameter(animParams.RunParam))
            animator.SetBool(animParams.RunParam, false);
        
        if (HasAnimatorParameter(animParams.AttackParam))
            animator.SetBool(animParams.AttackParam, false);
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
            Debug.Log($"[TacticalGuardAI] {message}");
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;

        Vector3 position = Application.isPlaying ? spawnPoint : transform.position;

        // Wander radius (cyan circle)
        Gizmos.color = Color.cyan;
        DrawWireCircle(position, wanderRadius, 32);

        // Spawn point (green sphere)
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(position, 0.5f);
        Gizmos.DrawLine(position, position + Vector3.up * 2f);

        // Detection range (yellow)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // Field of view (blue)
        Gizmos.color = Color.blue;
        Vector3 leftBoundary = Quaternion.Euler(0, -fieldOfViewAngle / 2f, 0) * transform.forward * detectionRange;
        Vector3 rightBoundary = Quaternion.Euler(0, fieldOfViewAngle / 2f, 0) * transform.forward * detectionRange;
        Gizmos.DrawLine(transform.position, transform.position + leftBoundary);
        Gizmos.DrawLine(transform.position, transform.position + rightBoundary);

        // Melee attack range (red)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Current wander target (white)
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
}
