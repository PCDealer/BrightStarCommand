using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class GunController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;

    [Header("Weapon Stats")]
    [SerializeField] private float bulletSpeed = 15f;
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private float bulletSpread = 2f;
    [SerializeField] private float aimSpread = 0.5f;
    [SerializeField] private int magazineCapacity = 12;
    [SerializeField] private float reloadDuration = 1.2f;
    
    private InputAction fireAction;
    private InputAction aimAction;
    private InputAction reloadAction;
    private float nextFireTime = 0f;
    private int currentAmmo;
    private bool isReloading;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        PlayerInput playerInput = GetComponentInParent<PlayerInput>();

        if (playerInput != null)
        {
            fireAction = playerInput.actions["Player/Fire"];
            aimAction = playerInput.actions.FindAction("Player/Aim");
            reloadAction = playerInput.actions.FindAction("Player/Reload");
        }

        currentAmmo = magazineCapacity;
    }

    // Update is called once per frame
    void Update()
    {
        //HandleAiming();

        if (reloadAction != null && reloadAction.WasPressedThisFrame())
        {
            StartReload();
        }

        if (!isReloading && currentAmmo > 0 && fireAction != null
            && fireAction.IsPressed() && Time.time >= nextFireTime)
        {
            Shoot();
            currentAmmo--;
            nextFireTime = Time.time + fireRate;
        }
    }

    private void StartReload()
    {
        if (!isReloading && currentAmmo < magazineCapacity)
        {
            StartCoroutine(Reload());
        }
    }

    private IEnumerator Reload()
    {
        isReloading = true;
        yield return new WaitForSeconds(reloadDuration);
        currentAmmo = magazineCapacity;
        isReloading = false;

        EnemyIdleAI.MakeNoise(transform.position, 7f);
    }

/*
    void HandleAiming()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 direction = (mousePos - transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
*/

    void Shoot()
    {
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();

        // Apply bullet spread
        float currentSpread = aimAction != null && aimAction.IsPressed() ? aimSpread : bulletSpread;
        float spreadAngle = Random.Range(-currentSpread, currentSpread);
        Vector2 shootDirection = Quaternion.Euler(0f, 0f, spreadAngle) * firePoint.up;

        rb.linearVelocity = shootDirection * bulletSpeed;

        EnemyIdleAI.MakeNoise(transform.position, 14f);
    }
}
