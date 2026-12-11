using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class GunController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform recoilTransform; // Masukkan Gun Pivot di sini
    [SerializeField] private Animator handsAnimator;    // Masukkan Animator Gun Body di sini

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

    [Header("Wall Obstruction (Anti-Tembus Dinding)")]
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float wallCheckDistance = 0.85f; // Jarak dari bahu ke ujung laras senjata
    [SerializeField] private float wallCheckRadius = 0.12f;   // Lebar deteksi laras senjata
    [SerializeField] private float maxWallPushback = 0.45f;   // Seberapa jauh tangan bisa ditarik ke belakang
    [SerializeField] private float wallPushbackSpeed = 18f;   // Kecepatan tangan menarik/maju kembali
    [SerializeField] private bool blockFireWhenBlocked = false; // Centang jika ingin senjata tidak bisa menembak saat mentok tembok

    private PlayerStats playerStats;

    private InputAction fireAction;
    private InputAction aimAction;
    private InputAction reloadAction;
    private CameraController cameraController;

    private float nextFireTime;
    private int currentAmmo;
    private bool isReloading;
    private bool isObstructedByWall;

    private Vector3 initialRecoilLocalPos;
    private Vector3 currentRecoilOffset;
    private Vector3 currentWallOffset;

    private static readonly int IsReloadingHash = Animator.StringToHash("IsReloading");

    void Awake()
    {
        // Fallback otomatis ke layer Border jika belum diatur di Inspector
        if (wallLayer.value == 0)
        {
            wallLayer = LayerMask.GetMask("Border", "border");
        }
    }

    void Start()
    {
        playerStats = GetComponentInParent<PlayerStats>();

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
        if (playerStats != null && playerStats.IsDead)
        {
            return;
        }

        HandleAiming();
        HandleWallObstruction();
        UpdateHandsPosition();

        if (reloadAction != null && reloadAction.WasPressedThisFrame())
        {
            StartReload();
        }

        bool canFire = !isReloading
            && currentAmmo > 0
            && (!blockFireWhenBlocked || !isObstructedByWall)
            && fireAction != null
            && fireAction.IsPressed()
            && Time.time >= nextFireTime;

        if (canFire)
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

    private void HandleWallObstruction()
    {
        if (recoilTransform == null) return;

        // Gunakan titik pangkal awal (sebelum mundur) agar deteksi tidak bergetar/jitter
        Vector3 baseWorldPos = recoilTransform.parent != null
            ? recoilTransform.parent.TransformPoint(initialRecoilLocalPos)
            : transform.position;

        Vector2 aimDirection = transform.up;
        RaycastHit2D hit = Physics2D.CircleCast(baseWorldPos, wallCheckRadius, aimDirection, wallCheckDistance, wallLayer);

        Vector3 targetWallOffset = Vector3.zero;
        if (hit.collider != null)
        {
            float penetration = wallCheckDistance - hit.distance;
            float pushbackAmount = Mathf.Clamp(penetration, 0f, maxWallPushback);
            targetWallOffset = Vector3.down * pushbackAmount;
            isObstructedByWall = pushbackAmount >= maxWallPushback * 0.85f;
        }
        else
        {
            isObstructedByWall = false;
        }

        currentWallOffset = Vector3.Lerp(currentWallOffset, targetWallOffset, wallPushbackSpeed * Time.deltaTime);
    }

    private void UpdateHandsPosition()
    {
        if (recoilTransform == null) return;

        currentRecoilOffset = Vector3.Lerp(currentRecoilOffset, Vector3.zero, recoilRecoverySpeed * Time.deltaTime);
        recoilTransform.localPosition = initialRecoilLocalPos + currentRecoilOffset + currentWallOffset;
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

    private void ApplyRecoil()
    {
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
        // Parameter 'true' menandakan suara tembakan sehingga range deteksi EnemyIdleAI melonjak tajam
        EnemyIdleAI.MakeNoise(transform.position, 15f, true);
    }

    // Visualisasi garis deteksi dinding di jendela Scene (garis kuning = jarak laras)
    private void OnDrawGizmosSelected()
    {
        Transform target = recoilTransform != null ? recoilTransform : transform;
        Vector3 basePos = Application.isPlaying && target.parent != null
            ? target.parent.TransformPoint(initialRecoilLocalPos)
            : target.position;

        Gizmos.color = Color.yellow;
        Vector3 endPos = basePos + transform.up * wallCheckDistance;
        Gizmos.DrawLine(basePos, endPos);
        Gizmos.DrawWireSphere(endPos, wallCheckRadius);
    }
}