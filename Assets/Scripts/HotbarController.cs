using UnityEngine;
using UnityEngine.UI;

public class HotbarController : MonoBehaviour
{
    [Header("Stamina Bar")]
    [SerializeField] private Slider staminaSlider;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Image staminaBackground;

    [Header("Bar Colors")]
    [SerializeField, Range(0f, 1f)] private float warningThreshold = 0.75f;
    [SerializeField, Range(0f, 1f)] private float criticalThreshold = 0.25f;
    [SerializeField] private Color normalFillColor = Color.green;
    [SerializeField] private Color normalBackgroundColor = Color.green;
    [SerializeField] private Color warningFillColor = Color.yellow;
    [SerializeField] private Color warningBackgroundColor = Color.yellow;
    [SerializeField] private Color criticalFillColor = Color.red;
    [SerializeField] private Color criticalBackgroundColor = Color.red;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    private void OnEnable()
    {
        
        PlayerStats.OnStaminaChanged += UpdateStaminaBar;
        
    }
    
    private void OnDisable()
    {
        
        PlayerStats.OnStaminaChanged -= UpdateStaminaBar;
        
    }

    private void UpdateStaminaBar(float staminaValue)
    {
        if (staminaSlider == null)
        {
            return;
        }

        staminaSlider.value = staminaValue;

        float staminaPercentage = staminaSlider.maxValue > 0f
            ? staminaValue / staminaSlider.maxValue
            : 0f;

        Color fillColor = normalFillColor;
        Color backgroundColor = normalBackgroundColor;

        if (staminaPercentage <= criticalThreshold)
        {
            fillColor = criticalFillColor;
            backgroundColor = criticalBackgroundColor;
        }
        else if (staminaPercentage <= warningThreshold)
        {
            fillColor = warningFillColor;
            backgroundColor = warningBackgroundColor;
        }

        if (staminaFill != null)
        {
            staminaFill.color = fillColor;
        }

        if (staminaBackground != null)
        {
            staminaBackground.color = backgroundColor;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
