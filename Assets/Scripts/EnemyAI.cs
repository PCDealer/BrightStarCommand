using UnityEngine;
using Pathfinding;

[RequireComponent(typeof(AIPath))]
[RequireComponent(typeof(AIDestinationSetter))]
public class EnemyAI : MonoBehaviour
{
    [Header("Targeting")]
    [SerializeField] private Transform target;

    [Header("Attack Stats")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 1.5f;
    
    private AIPath aiPath;
    private AIDestinationSetter destinationSetter;
    
    private float nextAttackTime;

    void Start()
    {
        aiPath = GetComponent<AIPath>();
        destinationSetter = GetComponent<AIDestinationSetter>();

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
            }
        }

        if (destinationSetter != null)
        {
            destinationSetter.target = target;
        }
    }

    void Update()
    {
        if (target != null)
        {
            float distanceToPlayer = Vector2.Distance(transform.position, target.position);

            if (distanceToPlayer <= attackRange)
            {
                aiPath.canMove = false;
                if (Time.time >= nextAttackTime)
                {
                    ExecuteAttack();
                }
            }
            else
            {
                aiPath.canMove = true;
            }
            
            HandleRotation();
        }
    }

    private void ExecuteAttack()
    {
        nextAttackTime = Time.time + attackCooldown;
        Debug.Log("Zombie menyerang Player!");

        PlayerStats playerStats = target.GetComponent<PlayerStats>();
        if (playerStats != null)
        {
        }
    }

    private void HandleRotation()
    {
        if (aiPath.desiredVelocity.sqrMagnitude > 0.1f && aiPath.canMove)
        {
            Vector2 direction = aiPath.desiredVelocity.normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);
            
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 360f * Time.deltaTime);
        }
    }
}