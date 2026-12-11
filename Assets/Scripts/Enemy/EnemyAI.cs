using System.Collections;
using UnityEngine;
using Pathfinding;

[RequireComponent(typeof(AIPath))]
[RequireComponent(typeof(AIDestinationSetter))]
public class EnemyAI : MonoBehaviour
{
    [Header("Targeting")]
    [SerializeField] private Transform target;

    [Header("Attack Stats")]
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float surfaceAttackReach = 0.45f; // Jarak dari tepi collider zombie ke tepi collider player
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float knockbackForce = 12f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackHitDelay = 0.2f;

    [Header("Modular Visuals & Animators")]
    [SerializeField] private Transform headTransform;
    [SerializeField] private Transform bodyTransform;
    [SerializeField] private Animator legsAnimator;
    [SerializeField] private Animator handsAnimator;

    [Header("Audio")]
    [SerializeField] private float stepInterval = 0.5f;
    private float stepTimer;

    private AIPath aiPath;
    private AIDestinationSetter destinationSetter;
    private PlayerStats cachedPlayerStats;
    private PlayerController cachedPlayerController;
    private Collider2D[] ownColliders;
    private Collider2D primarySolidCollider;
    private Collider2D playerSolidCollider;

    private float nextAttackTime;
    private bool isAttacking;

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private void Awake()
    {
        aiPath = GetComponent<AIPath>();
        destinationSetter = GetComponent<AIDestinationSetter>();
        ownColliders = GetComponentsInChildren<Collider2D>();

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
        EnemyIdleAI.RegisterEnemyColliders(ownColliders);
    }

    private void OnDisable()
    {
        EnemyIdleAI.UnregisterEnemyColliders(ownColliders);
    }

    void Start()
    {
        ResolvePlayerReferences();

        if (destinationSetter != null)
        {
            destinationSetter.target = target;
        }
    }

    private void ResolvePlayerReferences()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform.root;
            }
        }

        if (target != null)
        {
            cachedPlayerStats = target.GetComponentInParent<PlayerStats>()
                ?? target.GetComponentInChildren<PlayerStats>();
            cachedPlayerController = target.GetComponentInParent<PlayerController>()
                ?? target.GetComponentInChildren<PlayerController>();

            Collider2D[] playerCols = target.GetComponentsInChildren<Collider2D>();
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
        if (target == null)
        {
            ResolvePlayerReferences();
            if (destinationSetter != null) destinationSetter.target = target;
        }

        if (target != null)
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
            }

            HandleRotation();
            HandleFootsteps();
        }

        UpdateAnimations();
    }

    private bool IsPlayerInAttackRange(float extraMargin = 0f)
    {
        if (target == null) return false;

        float centerDistance = Vector2.Distance(transform.position, target.position);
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

    private void HandleFootsteps()
    {
        bool isMoving = aiPath.desiredVelocity.sqrMagnitude > 0.1f && aiPath.canMove;
        if (!isMoving)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            AudioClip clip = Resources.Load<AudioClip>("SoundEffect/Enemy/footstep");
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, transform.position, 0.5f);
            }
            stepTimer = stepInterval;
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

        if (target != null && IsPlayerInAttackRange(0.45f))
        {
            if (cachedPlayerStats == null) ResolvePlayerReferences();

            cachedPlayerStats?.TakeDamage(attackDamage);
            cachedPlayerController?.ApplyKnockback(transform.position, knockbackForce);
        }

        isAttacking = false;
    }

    private void HandleRotation()
    {
        Vector2 lookDir = Vector2.zero;

        if (!aiPath.canMove && target != null)
        {
            lookDir = (target.position - transform.position).normalized;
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
}