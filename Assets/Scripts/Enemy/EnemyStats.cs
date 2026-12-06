using UnityEngine;

public class EnemyStats : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        Debug.Log("Ouch!");
        if (currentHealth <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Max(currentHealth - amount, 0f);

        // TAMBAHKAN BARIS INI: Suara kesakitan kecil (radius 8f) agar teman sebelahnya langsung waspada
        EnemyIdleAI.MakeNoise(transform.position, 7f);

        if (currentHealth <= 0f)
        {
            // Suara kematian keras (radius 15f)
            EnemyIdleAI.MakeNoise(transform.position, 15f);
            Destroy(gameObject);
        }
    }
}