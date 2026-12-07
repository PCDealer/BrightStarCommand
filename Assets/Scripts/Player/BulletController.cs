using UnityEngine;

public class BulletController : MonoBehaviour
{
    [SerializeField] private float destroyTime = 1f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private LayerMask wallLayer;
    private bool hasHit;

    void Awake()
    {
        // Fallback otomatis jika lupa memilih layer Border di Inspector
        if (wallLayer.value == 0)
        {
            wallLayer = LayerMask.GetMask("Border", "border");
        }
    }

    void Start()
    {
        Destroy(gameObject, destroyTime);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    private void HandleHit(Collider2D hitCollider)
    {
        if (hasHit)
        {
            return;
        }

        // Abaikan collider milik Player sendiri
        if (hitCollider.transform.root.CompareTag("Player"))
        {
            return;
        }

        // 1. Cek jika mengenai Enemy
        Transform enemyRoot = hitCollider.transform;
        while (enemyRoot != null && !enemyRoot.CompareTag("Enemy"))
        {
            enemyRoot = enemyRoot.parent;
        }

        if (enemyRoot != null)
        {
            hasHit = true;
            EnemyStats enemyStats = enemyRoot.GetComponentInParent<EnemyStats>()
                ?? enemyRoot.GetComponentInChildren<EnemyStats>();
            enemyStats?.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        // 2. Cek jika mengenai tembok pada layer Border
        bool isWall = ((1 << hitCollider.gameObject.layer) & wallLayer.value) != 0;
        if (isWall)
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }
}