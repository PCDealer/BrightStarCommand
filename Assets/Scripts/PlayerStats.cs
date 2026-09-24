using System;
using UnityEngine;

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

    private bool staminaExhausted;
    public bool HasStamina => !staminaExhausted && stamina > 0f;
    public float CurrentStamina => stamina;

    public static event Action<float> OnStaminaChanged;

    void Start()
    {
        stamina = maxStamina;
    }

    private void Update()
    {
        stamina = Mathf.Min(stamina + staminaRecoveryRate * Time.deltaTime, maxStamina);

        if (staminaExhausted && stamina >= maxStamina)
        {
            staminaExhausted = false;
        }
        
        OnStaminaChanged?.Invoke(stamina);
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
}
