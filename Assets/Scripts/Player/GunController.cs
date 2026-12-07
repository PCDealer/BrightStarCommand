using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class GunController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform recoilTransform; // Masukkan Gun Pivot di sini
    [SerializeField] private Animator handsAnimator;    // Masukkan Animator Hands Sprite di sini

    [Header("Weapon Stats")]
    [SerializeField] private float bulletSpeed = 15f;
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private float bulletSpread = 2f;
    [SerializeField] private float aimSpread = 0.5f;
    [SerializeField] private int magazineCapacity = 12;
    [SerializeField] private float reloadDuration = 1.2f;

    [Header("Recoil Settings")]
    [SerializeField] private float recoilDistance = 0.15f;
    [SerializeField] private float maxRecoilDistance = 0.25f;
    [SerializeField] private float recoilRecoverySpeed = 14f;

    private InputAction fireAction;
    private InputAction aimAction;
    private InputAction reloadAction;
    private CameraController cameraController;

    private float nextFireTime;
    private int currentAmmo;
    private bool isReloading;

    private Vector3 initialRecoilLocalPos;
    private Vector3 currentRecoilOffset;

    private static readonly int IsReloadingHash = Animator.StringToHash("IsReloading");

    void Start()
    {
        PlayerInput playerInput = GetComponentInParent<PlayerInput>();
        cameraController = FindAnyObjectByType<CameraController>();

        if (playerInput != null)
        {
            fireAction = playerInput.actions["Player/Fire"];
            aimAction = playerInput.actions.FindAction("Player/Aim");
            reloadAction = playerInput.actions.FindAction("Player/Reload");
        }

        if (recoilTransform == null)
        {
            recoilTransform = transform;
        }

        initialRecoilLocalPos = recoilTransform.localPosition;
        currentAmmo = magazineCapacity;
    }

    void Update()
    {
        HandleAiming();
        RecoverRecoil();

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

    private void HandleAiming()
    {
        Vector3 mousePos = cameraController != null
            ? cameraController.GetMouseWorldPosition()
            : GetFallbackMouseWorldPos();

        Vector2 direction = mousePos - transform.position;
        if (direction.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private Vector3 GetFallbackMouseWorldPos()
    {
        if (Camera.main == null || Mouse.current == null)
            return transform.position + transform.up;

        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -Camera.main.transform.position.z));
        worldPos.z = 0f;
        return worldPos;
    }

    private void RecoverRecoil()
    {
        if (recoilTransform == null) return;

        currentRecoilOffset = Vector3.Lerp(currentRecoilOffset, Vector3.zero, recoilRecoverySpeed * Time.deltaTime);
        recoilTransform.localPosition = initialRecoilLocalPos + currentRecoilOffset;
    }

    private void ApplyRecoil()
    {
        // Geser mundur (-Y lokal karena depan karakter adalah +Y)
        currentRecoilOffset += Vector3.down * recoilDistance;
        currentRecoilOffset.y = Mathf.Clamp(currentRecoilOffset.y, -maxRecoilDistance, 0f);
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
        if (handsAnimator != null)
        {
            handsAnimator.SetBool(IsReloadingHash, true);
        }

        yield return new WaitForSeconds(reloadDuration);

        currentAmmo = magazineCapacity;
        isReloading = false;
        if (handsAnimator != null)
        {
            handsAnimator.SetBool(IsReloadingHash, false);
        }

        EnemyIdleAI.MakeNoise(transform.position, 7f);
    }

    void Shoot()
    {
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();

        float currentSpread = aimAction != null && aimAction.IsPressed() ? aimSpread : bulletSpread;
        float spreadAngle = Random.Range(-currentSpread, currentSpread);
        Vector2 shootDirection = Quaternion.Euler(0f, 0f, spreadAngle) * firePoint.up;

        rb.linearVelocity = shootDirection * bulletSpeed;

        ApplyRecoil();
        EnemyIdleAI.MakeNoise(transform.position, 15f);
    }
}