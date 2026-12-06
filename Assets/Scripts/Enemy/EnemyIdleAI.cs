using UnityEngine;
using Pathfinding;
using System; // Wajib ditambahkan untuk menggunakan Action/Event

[RequireComponent(typeof(AIPath))]
public class EnemyIdleAI : MonoBehaviour
{
    public enum AIState { Patrolling, Chasing, Investigating }
    
    [Header("Current State")]
    public AIState currentState = AIState.Patrolling;

    [Header("Targeting & Vision")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private float viewRadius = 7f; 
    [Range(0, 360)] [SerializeField] private float viewAngle = 120f; 
    [SerializeField] private LayerMask obstacleMask; 

    [Header("Patrol Settings")]
    [SerializeField] private float patrolRadius = 8f;
    [SerializeField] private float patrolWaitTime = 2f;
    
    [Header("Investigate Settings")]
    [SerializeField] private float investigateWaitTime = 3f; // Waktu AI mencari-cari di lokasi suara
    
    private float waitTimer;
    private Vector2 startingPosition;
    private Vector2 investigateTarget; // Koordinat asal suara

    private AIPath aiPath;

    // --- SISTEM PENDENGARAN GLOBAL ---
    public static event Action<Vector2, float> OnNoiseMade;

    // Fungsi ini bisa dipanggil dari script mana saja (Senjata, Musuh mati, dll)
    public static void MakeNoise(Vector2 position, float radius)
    {
        OnNoiseMade?.Invoke(position, radius);
    }

    // Mendaftarkan telinga zombie saat aktif
    private void OnEnable() => OnNoiseMade += HearNoise;
    private void OnDisable() => OnNoiseMade -= HearNoise;
    // ---------------------------------

    void Start()
    {
        aiPath = GetComponent<AIPath>();
        startingPosition = transform.position;

        if (playerTarget == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTarget = player.transform;
        }

        PickNewPatrolPoint();
    }

    void Update()
    {
        if (playerTarget == null) return;

        // Pengecekan mata prioritas utama: Jika melihat player di state APAPUN, langsung kejar!
        if (CanSeePlayer())
        {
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
                ChaseBehavior();
                // Jika player lari terlalu jauh, AI pergi ke lokasi terakhir player terlihat (Investigasi)
                if (Vector2.Distance(transform.position, playerTarget.position) > viewRadius * 1.5f)
                {
                    investigateTarget = playerTarget.position;
                    SetDestinationSafe(investigateTarget);
                    currentState = AIState.Investigating;
                }
                break;
        }

        HandleRotation();
    }

    // Reaksi saat mendengar suara
    private void HearNoise(Vector2 noisePosition, float noiseRadius)
    {
        // Jika sedang sibuk mengejar player, abaikan suara lain
        if (currentState == AIState.Chasing) return;

        float distanceToNoise = Vector2.Distance(transform.position, noisePosition);
        if (distanceToNoise <= noiseRadius)
        {
            Debug.Log("Zombie mendengar sesuatu! Menginvestigasi...");
            investigateTarget = noisePosition;
            SetDestinationSafe(investigateTarget);
            currentState = AIState.Investigating;
        }
    }

    private void PatrolBehavior()
    {
        aiPath.canMove = true;
        
        if (aiPath.reachedDestination || !aiPath.hasPath)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                PickNewPatrolPoint();
                waitTimer = UnityEngine.Random.Range(patrolWaitTime - 1f, patrolWaitTime + 1f); // Waktu tunggu acak
            }
        }
    }

    private void InvestigateBehavior()
    {
        aiPath.canMove = true;

        // Jika sudah sampai di lokasi suara
        if (aiPath.reachedDestination || !aiPath.hasPath)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                // Jika tidak menemukan apa-apa setelah beberapa detik, kembali patroli
                currentState = AIState.Patrolling;
                PickNewPatrolPoint();
                waitTimer = patrolWaitTime;
            }
        }
        else
        {
            waitTimer = investigateWaitTime; // Reset timer jika masih dalam perjalanan
        }
    }

    private void PickNewPatrolPoint()
    {
        Vector2 randomDirection = UnityEngine.Random.insideUnitCircle * patrolRadius;
        Vector3 randomPoint = new Vector3(startingPosition.x + randomDirection.x, startingPosition.y + randomDirection.y, 0f);
        SetDestinationSafe(randomPoint);
    }

    // Fungsi bantuan agar koordinat acak selalu ditaruh di area biru yang aman
    private void SetDestinationSafe(Vector2 targetPos)
    {
        NNInfo nearestNode = AstarPath.active.GetNearest(targetPos, NNConstraint.Default);
        if (nearestNode.node != null) aiPath.destination = nearestNode.position;
        else aiPath.destination = startingPosition;
    }

    private void ChaseBehavior()
    {
        aiPath.canMove = true;
        aiPath.destination = playerTarget.position; 
    }

    private bool CanSeePlayer()
    {
        Vector2 directionToPlayer = (playerTarget.position - transform.position).normalized;
        float distanceToPlayer = Vector2.Distance(transform.position, playerTarget.position);

        if (distanceToPlayer <= viewRadius)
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
        if (aiPath.desiredVelocity.sqrMagnitude > 0.1f && aiPath.canMove)
        {
            Vector2 direction = aiPath.desiredVelocity.normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 360f * Time.deltaTime);
        }
    }
}