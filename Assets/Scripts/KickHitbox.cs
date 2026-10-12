using UnityEngine;

public class KickHitbox : MonoBehaviour
{
    [Header("Physics Settings")]
    [SerializeField] private float kickForce = 20f;
    [SerializeField] private string enemyTag = "Enemy";

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Transform mainTarget = collision.transform.root;
        
        if (mainTarget.CompareTag(enemyTag))
        {
            Rigidbody2D enemyRb = mainTarget.GetComponent<Rigidbody2D>();

            if (enemyRb != null)
            {
                Vector2 pushDirection = -transform.up;

                enemyRb.linearVelocity = Vector2.zero;

                enemyRb.AddForce(pushDirection * kickForce, ForceMode2D.Impulse);
            
            }
        }
    }
}
