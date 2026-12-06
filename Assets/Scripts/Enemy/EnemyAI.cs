using UnityEngine;
using Pathfinding; // Wajib untuk A* Pathfinding Project

// Mengganti NavMeshAgent menjadi komponen A* Pathfinding
[RequireComponent(typeof(AIPath))]
[RequireComponent(typeof(AIDestinationSetter))]
public class EnemyAI : MonoBehaviour // Class diubah menjadi EnemyAI agar sesuai dengan nama file
{
    [Header("Targeting")]
    [SerializeField] private Transform target;

    [Header("Attack Stats")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 1.5f;

    [Header("Audio")]
    [SerializeField] private float stepInterval = 0.5f;
    private float stepTimer;

    // Variabel ini sebelumnya hilang, yang menyebabkan error CS0103
    private AIPath aiPath;
    private AIDestinationSetter destinationSetter;
    
    private float nextAttackTime;

    void Start()
    {
        // Mengambil komponen pergerakan A*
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

        // Set target agar zombie mengejar player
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
                aiPath.canMove = false; // Berhenti saat masuk jarak serang
                if (Time.time >= nextAttackTime)
                {
                    ExecuteAttack();
                }
            }
            else
            {
                aiPath.canMove = true; // Kejar lagi jika player menjauh
            }
            
            HandleRotation();
        }
    }

    private void HandleFootsteps()
    {
        bool isMoving = aiPath.desiredVelocity.sqrMagnitude > 0.1f && aiPath.canMove;
        if (!isMoving) { stepTimer = 0f; return; }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            AudioSource.PlayClipAtPoint(Resources.Load<AudioClip>("SoundEffect/Enemy/footstep"), transform.position, 0.5f);
            stepTimer = stepInterval;
        }
    }
    private void ExecuteAttack()
    {
        nextAttackTime = Time.time + attackCooldown;
        Debug.Log("Zombie menyerang Player!");

        // Berikan damage ke PlayerStats
        PlayerStats playerStats = target.GetComponent<PlayerStats>();
        if (playerStats != null)
        {
            // playerStats.TakeDamage(attackDamage); // Aktifkan ini jika TakeDamage sudah dibuat di PlayerStats
        }
    }

    private void HandleRotation()
    {
        // Menggunakan arah pergerakan A* (desiredVelocity) untuk memutar sprite 2D
        if (aiPath.desiredVelocity.sqrMagnitude > 0.1f && aiPath.canMove)
        {
            Vector2 direction = aiPath.desiredVelocity.normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);
            
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 360f * Time.deltaTime);
        }
    }
}