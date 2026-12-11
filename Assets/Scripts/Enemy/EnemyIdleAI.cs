using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Pathfinding;

[RequireComponent(typeof(AIPath))]
public class EnemyIdleAI : MonoBehaviour
{
    public enum AIState { Patrolling, Chasing, Investigating }

    [Header("Current State")]
    public AIState currentState = AIState.Patrolling;

    [Header("Targeting & Vision")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private float viewRadius = 7f;
    [SerializeField] private float gunshotAlertRadius = 20f;
    [SerializeField] private float alertDuration = 5f;
    [Range(0, 360)][SerializeField] private float viewAngle = 120f;
    [SerializeField] private LayerMask obstacleMask;

    [Header("Patrol & Search Settings")]
    [SerializeField] private float patrolRadius = 8f;
    [SerializeField] private float patrolWaitTime = 2f;
    [SerializeField] private float investigateWaitTime = 3f;
    [SerializeField] private float minPointSeparation = 1.8f;
    [SerializeField] private float nearbySearchSpread = 4f;

    [Header("Attack Stats")]
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float surfaceAttackReach = 0.45f; // Jarak dari tepi collider zombie ke tepi collider player
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float knockbackForce = 12f;
    [SerializeField] private float attackCooldown = 1.4f;
    [SerializeField] private float attackHitDelay = 0.2f;

    [Header("Modular Visuals & Animators")]
    [SerializeField] private Transform headTransform;
    [SerializeField] private Transform bodyTransform;
    [SerializeField] private Animator legsAnimator;
    [SerializeField] private Animator handsAnimator;

    private AIPath aiPath;
    private PlayerStats cachedPlayerStats;
    private PlayerController cachedPlayerController;
    private Collider2D[] ownColliders;
    private Collider2D primarySolidCollider;
    private Collider2D playerSolidCollider;

    private float waitTimer;
    private float nextAttackTime;
    private float alertTimer;
    private float currentDetectionRadius;
    private bool isAlertedByGunshot;
    private bool isAttacking;

    private Vector2 startingPosition;
    private Vector2 investigateTarget;
    private Vector2 claimedTargetPoint;
    private bool hasClaimedPoint;

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private static readonly List<EnemyIdleAI> ActiveIdleZombies = new List<EnemyIdleAI>();
    private static readonly List<Collider2D> AllEnemyColliders = new List<Collider2D>();

    public static event Action<Vector2, float, bool> OnNoiseMade;

    public static void MakeNoise(Vector2 position, float radius)
    {
        OnNoiseMade?.Invoke(position, radius, false);
    }

    public static void MakeNoise(Vector2 position, float radius, bool isGunshot)
    {
        OnNoiseMade?.Invoke(position, radius, isGunshot);
    }

    private void Awake()
    {
        aiPath = GetComponent<AIPath>();
        ownColliders = GetComponentsInChildren<Collider2D>();
        currentDetectionRadius = viewRadius;

        foreach (Collider2D col in ownColliders)
        {
            if (col != null && !col.isTrigger)
            {
                primarySolidCollider = col;
                break;
            }
        }
    }

    private void OnEnable()
    {
        OnNoiseMade += HearNoise;
        ActiveIdleZombies.Add(this);
        RegisterEnemyColliders(ownColliders);
    }

    private void OnDisable()
    {
        OnNoiseMade -= HearNoise;
        ActiveIdleZombies.Remove(this);
        UnregisterEnemyColliders(ownColliders);
        hasClaimedPoint = false;
    }

    public static void RegisterEnemyColliders(Collider2D[] colliders)
    {
        if (colliders == null) return;

        AllEnemyColliders.RemoveAll(c => c == null);
        foreach (Collider2D col in colliders)
        {
            if (col == null || col.isTrigger) continue;

            foreach (Collider2D other in AllEnemyColliders)
            {
                if (other != null && other != col)
                {
                    Physics2D.IgnoreCollision(col, other, true);
                }
            }

            if (!AllEnemyColliders.Contains(col))
            {
                AllEnemyColliders.Add(col);
            }
        }
    }

    public static void UnregisterEnemyColliders(Collider2D[] colliders)
    {
        if (colliders == null) return;

        foreach (Collider2D col in colliders)
        {
            AllEnemyColliders.Remove(col);
        }
    }

    void Start()
    {
        startingPosition = transform.position;
        ResolvePlayerReferences();
        PickNewPatrolPoint();
    }

    private void ResolvePlayerReferences()
    {
        if (playerTarget == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTarget = player.transform.root;
            }
        }

        if (playerTarget != null)
        {
            cachedPlayerStats = playerTarget.GetComponentInParent<PlayerStats>()
                ?? playerTarget.GetComponentInChildren<PlayerStats>();
            cachedPlayerController = playerTarget.GetComponentInParent<PlayerController>()
                ?? playerTarget.GetComponentInChildren<PlayerController>();

            Collider2D[] playerCols = playerTarget.GetComponentsInChildren<Collider2D>();
            foreach (Collider2D col in playerCols)
            {
                if (col != null && !col.isTrigger)
                {
                    playerSolidCollider = col;
                    break;
                }
            }
        }
    }

    void Update()
    {
        if (playerTarget == null)
        {
            ResolvePlayerReferences();
            if (playerTarget == null) return;
        }

        UpdateAlertTimer();

        if (CanDetectPlayer())
        {
            hasClaimedPoint = false;
            currentState = AIState.Chasing;
        }

        switch (currentState)
        {
            case AIState.Patrolling:
                PatrolBehavior();
                break;

            case AIState.Investigating:
                InvestigateBehavior();
                break;

            case AIState.Chasing:
                ChaseAndAttackBehavior();
                float loseSightRange = currentDetectionRadius * 1.4f;
                if (Vector2.Distance(transform.position, playerTarget.position) > loseSightRange)
                {
                    investigateTarget = FindAvailablePointNear(playerTarget.position, nearbySearchSpread);
                    SetDestinationSafe(investigateTarget);
                    currentState = AIState.Investigating;
                }
                break;
        }

        HandleRotation();
        UpdateAnimations();
    }

    private bool IsPlayerInAttackRange(float extraMargin = 0f)
    {
        if (playerTarget == null) return false;

        float centerDistance = Vector2.Distance(transform.position, playerTarget.position);
        if (centerDistance <= attackRange + extraMargin)
        {
            return true;
        }

        if (primarySolidCollider != null && playerSolidCollider != null)
        {
            ColliderDistance2D colDist = Physics2D.Distance(primarySolidCollider, playerSolidCollider);
            if (colDist.isValid && colDist.distance <= surfaceAttackReach + extraMargin)
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateAlertTimer()
    {
        if (isAlertedByGunshot)
        {
            alertTimer -= Time.deltaTime;
            if (alertTimer <= 0f)
            {
                isAlertedByGunshot = false;
                currentDetectionRadius = viewRadius;
            }
        }
        else
        {
            currentDetectionRadius = viewRadius;
        }
    }

    private void HearNoise(Vector2 noisePosition, float noiseRadius, bool isGunshot)
    {
        if (isGunshot)
        {
            isAlertedByGunshot = true;
            alertTimer = alertDuration;
            currentDetectionRadius = gunshotAlertRadius;

            if (playerTarget != null && Vector2.Distance(transform.position, playerTarget.position) <= currentDetectionRadius)
            {
                hasClaimedPoint = false;
                currentState = AIState.Chasing;
                return;
            }
        }

        if (currentState == AIState.Chasing) return;

        float effectiveHearingRadius = isGunshot ? Mathf.Max(noiseRadius, gunshotAlertRadius) : noiseRadius;
        float distanceToNoise = Vector2.Distance(transform.position, noisePosition);

        if (distanceToNoise <= effectiveHearingRadius)
        {
            investigateTarget = FindAvailablePointNear(noisePosition, nearbySearchSpread);
            SetDestinationSafe(investigateTarget);
            currentState = AIState.Investigating;
        }
    }

    private void PatrolBehavior()
    {
        aiPath.canMove = true;

        if (aiPath.reachedDestination || !aiPath.hasPath)
        {
            hasClaimedPoint = false;
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                PickNewPatrolPoint();
                waitTimer = UnityEngine.Random.Range(Mathf.Max(0.5f, patrolWaitTime - 1f), patrolWaitTime + 1f);
            }
        }
    }

    private void InvestigateBehavior()
    {
        aiPath.canMove = true;

        if (aiPath.reachedDestination || !aiPath.hasPath)
        {
            hasClaimedPoint = false;
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                currentState = AIState.Patrolling;
                PickNewPatrolPoint();
                waitTimer = patrolWaitTime;
            }
        }
        else
        {
            waitTimer = investigateWaitTime;
        }
    }

    private void ChaseAndAttackBehavior()
    {
        if (IsPlayerInAttackRange())
        {
            aiPath.canMove = false;

            if (!isAttacking && Time.time >= nextAttackTime)
            {
                StartCoroutine(ExecuteAttackRoutine());
            }
        }
        else
        {
            aiPath.canMove = true;
            aiPath.destination = playerTarget.position;
        }
    }

    private IEnumerator ExecuteAttackRoutine()
    {
        isAttacking = true;
        nextAttackTime = Time.time + attackCooldown;

        if (handsAnimator != null)
        {
            handsAnimator.SetTrigger(AttackHash);
        }

        if (attackHitDelay > 0f)
        {
            yield return new WaitForSeconds(attackHitDelay);
        }

        if (playerTarget != null && IsPlayerInAttackRange(0.45f))
        {
            if (cachedPlayerStats == null) ResolvePlayerReferences();

            cachedPlayerStats?.TakeDamage(attackDamage);
            cachedPlayerController?.ApplyKnockback(transform.position, knockbackForce);
        }

        isAttacking = false;
    }

    private void PickNewPatrolPoint()
    {
        Vector2 randomDirection = UnityEngine.Random.insideUnitCircle * patrolRadius;
        Vector2 rawPoint = startingPosition + randomDirection;
        Vector2 uniqueWalkablePoint = FindAvailablePointNear(rawPoint, 3f);
        SetDestinationSafe(uniqueWalkablePoint);
    }

    private Vector2 FindAvailablePointNear(Vector2 desiredCenter, float spreadRadius)
    {
        Vector2 baseWalkable = SnapToWalkableNode(desiredCenter);
        if (!IsPointClaimedByOther(baseWalkable))
        {
            claimedTargetPoint = baseWalkable;
            hasClaimedPoint = true;
            return baseWalkable;
        }

        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = UnityEngine.Random.Range(minPointSeparation, spreadRadius);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
            Vector2 candidate = SnapToWalkableNode(desiredCenter + offset);

            if (!IsPointClaimedByOther(candidate))
            {
                claimedTargetPoint = candidate;
                hasClaimedPoint = true;
                return candidate;
            }
        }

        claimedTargetPoint = baseWalkable;
        hasClaimedPoint = true;
        return baseWalkable;
    }

    private bool IsPointClaimedByOther(Vector2 point)
    {
        for (int i = 0; i < ActiveIdleZombies.Count; i++)
        {
            EnemyIdleAI other = ActiveIdleZombies[i];
            if (other == null || other == this || !other.hasClaimedPoint) continue;

            if (Vector2.Distance(other.claimedTargetPoint, point) < minPointSeparation)
            {
                return true;
            }
        }
        return false;
    }

    private Vector2 SnapToWalkableNode(Vector2 targetPos)
    {
        if (AstarPath.active == null) return targetPos;

        NNInfo nearestNode = AstarPath.active.GetNearest(targetPos, NNConstraint.Default);
        return nearestNode.node != null ? (Vector2)nearestNode.position : startingPosition;
    }

    private void SetDestinationSafe(Vector2 targetPos)
    {
        aiPath.destination = SnapToWalkableNode(targetPos);
    }

    private bool CanDetectPlayer()
    {
        Vector2 directionToPlayer = (playerTarget.position - transform.position).normalized;
        float distanceToPlayer = Vector2.Distance(transform.position, playerTarget.position);

        if (isAlertedByGunshot && distanceToPlayer <= currentDetectionRadius)
        {
            return true;
        }

        if (distanceToPlayer <= currentDetectionRadius)
        {
            float angleToPlayer = Vector2.Angle(transform.up, directionToPlayer);
            if (angleToPlayer <= viewAngle / 2f)
            {
                if (!Physics2D.Raycast(transform.position, directionToPlayer, distanceToPlayer, obstacleMask))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private void HandleRotation()
    {
        Vector2 lookDir = Vector2.zero;

        if (currentState == AIState.Chasing && !aiPath.canMove && playerTarget != null)
        {
            lookDir = (playerTarget.position - transform.position).normalized;
        }
        else if (aiPath.desiredVelocity.sqrMagnitude > 0.1f && aiPath.canMove)
        {
            lookDir = aiPath.desiredVelocity.normalized;
        }

        if (lookDir.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg - 90f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 360f * Time.deltaTime);
        }
    }

    private void UpdateAnimations()
    {
        bool isMoving = aiPath.canMove && aiPath.desiredVelocity.sqrMagnitude > 0.05f;

        if (legsAnimator != null)
        {
            legsAnimator.SetBool(IsMovingHash, isMoving);
        }

        if (handsAnimator != null)
        {
            handsAnimator.SetBool(IsMovingHash, isMoving);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isAlertedByGunshot ? Color.red : Color.yellow;
        float radiusToDraw = Application.isPlaying ? currentDetectionRadius : viewRadius;
        Gizmos.DrawWireSphere(transform.position, radiusToDraw);

        if (hasClaimedPoint)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(claimedTargetPoint, 0.2f);
        }
    }
}