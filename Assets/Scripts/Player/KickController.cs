using System.Collections;
using UnityEngine;

public class KickController : MonoBehaviour
{
    [Header("Kick Settings")]
    [SerializeField] private Collider2D kickHitbox;
    [SerializeField] public float kickDuration = 0.15f;
    [SerializeField] public float kickCooldown = 0.5f;

    private bool isKicking = false;
    private PlayerStats playerStats;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerStats = GetComponent<PlayerStats>();

        if (kickHitbox != null)
        {
            kickHitbox.enabled = false;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void ExecuteKick()
    {
        if (!isKicking
            && playerStats != null
            && playerStats.TryConsumeStamina(playerStats.KickStaminaRate))
        {
            StartCoroutine(PerformKick());
        }
    }

    private IEnumerator PerformKick()
    {
        isKicking = true;
        kickHitbox.enabled = true;

        yield return new WaitForSeconds(kickDuration);

        kickHitbox.enabled = false;

        yield return new WaitForSeconds(kickCooldown - kickDuration);
        isKicking = false;
    }
}
