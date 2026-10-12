using UnityEngine;

public class BulletController : MonoBehaviour
{
    [SerializeField] private float destroyTime = 1f;
    [SerializeField] private float damage = 10f;
    private bool hasHit;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, destroyTime);
    }

    // Update is called once per frame
    void Update()
    {
        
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
        }
    }
}
