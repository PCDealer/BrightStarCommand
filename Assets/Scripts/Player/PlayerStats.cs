using System;
using UnityEngine;
using UnityEngine.Serialization;

public class PlayerStats : MonoBehaviour
{
    [Header("Player Health & Armor")]
    [SerializeField] private float health = 100f;
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float armor = 50f;
    [SerializeField] private float maxArmor = 50f;
    [SerializeField] private bool useArmorAbsorption = false; // Centang jika ingin armor menyerap damage dulu

    [Header("Stamina Settings")]
    [SerializeField] private float stamina = 100f;
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRecoveryRate = 20f;
    [FormerlySerializedAs("staminaConsumptionRate")]
    [SerializeField] private float sprintStaminaRate = 100f;

    private bool staminaExhausted;
    private bool staminaConsumptionActive;
    private bool isDead;

    public bool HasStamina => !staminaExhausted && stamina > 0f;
    public float CurrentStamina => stamina;
    public float CurrentHealth => health;
    public float MaxHealth => maxHealth;
    public bool IsDead => isDead;

    public static event Action<float> OnStaminaChanged;
    public static event Action<float, float> OnHealthChanged; // (currentHealth, maxHealth)
    public static event Action OnPlayerDied;

    void Start()
    {
        health = maxHealth;
        stamina = maxStamina;
        OnHealthChanged?.Invoke(health, maxHealth);
    }

    private void Update()
    {
        if (isDead) return;

        float deltaTime = Time.deltaTime;
        stamina = Mathf.Min(stamina + staminaRecoveryRate * deltaTime, maxStamina);

        if (staminaExhausted && stamina >= maxStamina)
        {
            staminaExhausted = false;
        }

        if (staminaConsumptionActive)
        {
            stamina = Mathf.Max(stamina - sprintStaminaRate * deltaTime, 0f);
            if (stamina <= 0f)
            {
                staminaExhausted = true;
            }
        }

        OnStaminaChanged?.Invoke(stamina);
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f) return;

        float remainingDamage = amount;

        if (useArmorAbsorption && armor > 0f)
        {
            float absorbed = Mathf.Min(armor, remainingDamage * 0.5f);
            armor -= absorbed;
            remainingDamage -= absorbed;
        }

        health = Mathf.Max(health - remainingDamage, 0f);
        OnHealthChanged?.Invoke(health, maxHealth);
        Debug.Log($"Player diserang! Sisa Health: {health}/{maxHealth}");

        if (health <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f) return;

        health = Mathf.Min(health + amount, maxHealth);
        OnHealthChanged?.Invoke(health, maxHealth);
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;
        Debug.Log("Player Mati!");
        OnPlayerDied?.Invoke();
    }

    public void SetStaminaConsumptionActive(bool isActive)
    {
        staminaConsumptionActive = isActive;
    }

    public void ConsumeStamina(float amount)
    {
        stamina = Mathf.Max(stamina - amount, 0f);

        if (stamina <= 0f)
        {
            staminaExhausted = true;
        }

        OnStaminaChanged?.Invoke(stamina);
    }

    public bool TryConsumeStamina(float amount)
    {
        if (stamina < amount)
        {
            return false;
        }

        ConsumeStamina(amount);
        return true;
    }
}