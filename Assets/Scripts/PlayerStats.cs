using System;
using UnityEngine;
using UnityEngine.Serialization;

public class PlayerStats : MonoBehaviour
{
    [Header("Player Stats")]
    [SerializeField] private float health = 100f;
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float armor = 50f;
    [SerializeField] private float maxArmor = 50f;
    [SerializeField] private float stamina = 100f;
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRecoveryRate = 20f;
    [FormerlySerializedAs("staminaConsumptionRate")]
    [SerializeField] private float sprintStaminaRate = 100f;
    [SerializeField] private float kickStaminaRate = 20f;

    private bool staminaExhausted;
    private bool staminaConsumptionActive;
    public bool HasStamina => !staminaExhausted && stamina > 0f;
    public float CurrentStamina => stamina;

    public static event Action<float> OnStaminaChanged;

    void Start()
    {
        stamina = maxStamina;
    }

    private void Update()
    {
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

    public float KickStaminaRate => kickStaminaRate;
}
