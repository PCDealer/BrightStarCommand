using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 7f;
    [SerializeField] private float runSpeed = 10f;
    [SerializeField] private float movementDamping = 0.1f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField] private float moveDuration = 0.5f;
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Knockback Settings")]
    [SerializeField] private float knockbackDecay = 12f; // Semakin besar, semakin cepat player pulih dari dorongan

    [Header("Character Parts & Rotation")]
    [SerializeField] private Transform legsTransform;
    [SerializeField] private float maxLegsAngleOffset = 45f;
    [SerializeField] private float legsRotationDamping = 0.08f;
    [SerializeField] private Transform bodyTransform;
    [SerializeField] private float bodyRotationDamping = 0.08f;
    [SerializeField] private Transform headTransform;
    [SerializeField] private float maxHeadAngle = 55f;
    [SerializeField] private float headRotationDamping = 0.04f;

    [Header("Character Animators")]
    [SerializeField] private Animator legsAnimator;

    [Header("Aim Light")]
    [SerializeField] private Light2D aimLight;
    [SerializeField] private float normalLightScale = 1f;
    [SerializeField] private float aimLightScale = 1.6f;
    [SerializeField] private float lightLerpSpeed = 8f;

    private Rigidbody2D rb;
    private PlayerInput playerInput;
    private PlayerStats playerStats;
    private InputAction sprintAction;
    private InputAction crouchAction;
    private InputAction aimAction;
    private CameraController cameraController;

    private bool isMoving;
    private bool isSprinting;
    private bool isCrouching;
    private bool canSprint = true;
    private bool isAiming;

    private Vector2 rawInput;
    private Vector3 smoothMovement;
    private Vector3 smoothInputVelocity;
    private Vector2 knockbackVelocity;
    private Coroutine speedTransitionCoroutine;
    private float moveSpeed;
    private float targetMoveSpeed;

    private float legsBaseAngle;
    private float currentLegsAngle;
    private float legsAngleVelocity;

    private float bodyBaseAngle;
    private float currentBodyAngle;
    private float bodyAngleVelocity;

    private float headBaseAngle;
    private float currentHeadAngle;
    private float headAngleVelocity;

    private float targetLightScale;

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerInput = GetComponent<PlayerInput>();
        playerStats = GetComponent<PlayerStats>();
        PlayerStats.OnPlayerDied += HandlePlayerDied;
        cameraController = FindAnyObjectByType<CameraController>();

        if (legsTransform != null)
            legsBaseAngle = legsTransform.localEulerAngles.z;

        if (bodyTransform != null)
            bodyBaseAngle = bodyTransform.localEulerAngles.z;

        if (headTransform != null)
            headBaseAngle = headTransform.localEulerAngles.z;

        if (playerInput != null)
        {
            sprintAction = playerInput.actions.FindAction("Player/Sprint", false);
            crouchAction = playerInput.actions.FindAction("Player/Crouch", false);
            aimAction = playerInput.actions.FindAction("Player/Aim", false);

            if (sprintAction != null)
            {
                sprintAction.actionMap.Enable();
                sprintAction.performed += HandleSprint;
                sprintAction.canceled += HandleSprint;
            }

            if (crouchAction != null)
            {
                crouchAction.actionMap.Enable();
                crouchAction.performed += HandleCrouch;
                crouchAction.canceled += HandleCrouch;
            }
        }

        if (aimLight != null)
        {
            targetLightScale = normalLightScale;
            aimLight.transform.localScale = new Vector3(normalLightScale, normalLightScale, aimLight.transform.localScale.z);
        }
    }

    void Update()
    {
        // Taruh di baris paling atas Update()
        if (playerStats != null && playerStats.IsDead) return;

        bool aimPressed = aimAction != null && aimAction.IsPressed();
        if (aimPressed != isAiming)
        {
            isAiming = aimPressed;
            if (isAiming)
            {
                isSprinting = false;
            }

            if (aimLight != null)
            {
                targetLightScale = isAiming ? aimLightScale : normalLightScale;
            }

            cameraController?.SetAiming(isAiming);
            UpdateMovementState();
        }

        Vector3 mousePos = cameraController != null
            ? cameraController.GetMouseWorldPosition()
            : transform.position;
        Vector2 pointerDirection = mousePos - transform.position;
        cameraController?.UpdateAimFraming(transform, mousePos, isAiming);

        HandleCharacterRotations(mousePos, pointerDirection);

        if (aimLight != null)
        {
            Vector3 currentScale = aimLight.transform.localScale;
            float nextScale = Mathf.Lerp(currentScale.x, targetLightScale, lightLerpSpeed * Time.deltaTime);
            aimLight.transform.localScale = new Vector3(nextScale, nextScale, currentScale.z);
        }

        Vector3 targetInput = new Vector3(rawInput.x, rawInput.y, 0f).normalized;
        smoothMovement = Vector3.SmoothDamp(smoothMovement, targetInput, ref smoothInputVelocity, movementDamping);

        canSprint = playerStats != null && playerStats.HasStamina;

        if (isSprinting && !canSprint)
        {
            isSprinting = false;
            UpdateMovementState();
        }

        playerStats?.SetStaminaConsumptionActive(isSprinting && isMoving);
        UpdateAnimations();
    }

    public void ApplyKnockback(Vector2 attackerPosition, float force)
    {
        if (force <= 0f) return;

        Vector2 pushDirection = (Vector2)transform.position - attackerPosition;
        if (pushDirection.sqrMagnitude < 0.0001f)
        {
            pushDirection = -transform.up;
        }
        else
        {
            pushDirection.Normalize();
        }

        knockbackVelocity = pushDirection * force;
    }

    private void HandleCharacterRotations(Vector3 mousePos, Vector2 pointerDirection)
    {
        // 1. Badan menghadap arah kursor/tembakan secara mulus
        if (bodyTransform != null && pointerDirection.sqrMagnitude > 0.001f)
        {
            float targetBodyAngle = Mathf.Atan2(pointerDirection.y, pointerDirection.x) * Mathf.Rad2Deg - 90f;
            currentBodyAngle = Mathf.SmoothDampAngle(
                currentBodyAngle,
                targetBodyAngle,
                ref bodyAngleVelocity,
                bodyRotationDamping);
            bodyTransform.localRotation = Quaternion.Euler(0f, 0f, bodyBaseAngle + currentBodyAngle);
        }

        // 2. Kaki mengikuti arah gerak / badan dengan batas sudut pinggang
        if (legsTransform != null)
        {
            Vector2 moveDir = new Vector2(smoothMovement.x, smoothMovement.y);
            float targetLegsAngle;

            if (moveDir.sqrMagnitude > 0.001f)
            {
                float moveAngle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg - 90f;
                float angleDiff = Mathf.DeltaAngle(currentBodyAngle, moveAngle);

                if (Mathf.Abs(angleDiff) > 95f)
                {
                    moveAngle += 180f;
                    angleDiff = Mathf.DeltaAngle(currentBodyAngle, moveAngle);
                }

                float clampedMoveOffset = Mathf.Clamp(angleDiff, -maxLegsAngleOffset, maxLegsAngleOffset);
                targetLegsAngle = currentBodyAngle + clampedMoveOffset;
            }
            else
            {
                float idleDiff = Mathf.DeltaAngle(currentBodyAngle, currentLegsAngle);
                float clampedIdleOffset = Mathf.Clamp(idleDiff, -maxLegsAngleOffset, maxLegsAngleOffset);
                targetLegsAngle = currentBodyAngle + clampedIdleOffset;
            }

            currentLegsAngle = Mathf.SmoothDampAngle(
                currentLegsAngle,
                targetLegsAngle,
                ref legsAngleVelocity,
                legsRotationDamping);

            float finalDiff = Mathf.DeltaAngle(currentBodyAngle, currentLegsAngle);
            if (Mathf.Abs(finalDiff) > maxLegsAngleOffset)
            {
                currentLegsAngle = currentBodyAngle + Mathf.Clamp(finalDiff, -maxLegsAngleOffset, maxLegsAngleOffset);
            }

            legsTransform.localRotation = Quaternion.Euler(0f, 0f, legsBaseAngle + currentLegsAngle);
        }

        // 3. Kepala mengikuti arah tembak relatif terhadap badan, dibatasi (-maxHeadAngle s/d +maxHeadAngle)
        if (headTransform != null && bodyTransform != null)
        {
            Vector2 headToMouse = mousePos - headTransform.position;
            if (headToMouse.sqrMagnitude > 0.001f)
            {
                Vector2 localHeadDir = bodyTransform.InverseTransformDirection(headToMouse);
                float rawHeadAngle = Mathf.Atan2(-localHeadDir.x, localHeadDir.y) * Mathf.Rad2Deg;
                float clampedHeadAngle = Mathf.Clamp(rawHeadAngle, -maxHeadAngle, maxHeadAngle);

                currentHeadAngle = Mathf.SmoothDamp(
                    currentHeadAngle,
                    clampedHeadAngle,
                    ref headAngleVelocity,
                    headRotationDamping);

                headTransform.localRotation = Quaternion.Euler(0f, 0f, headBaseAngle + currentHeadAngle);
            }
        }
    }

    private void UpdateAnimations()
    {
        if (legsAnimator != null)
        {
            bool shouldAnimateLegs = isMoving && !isCrouching && !isAiming;

            legsAnimator.SetBool(IsMovingHash, shouldAnimateLegs);
            legsAnimator.SetBool(IsRunningHash, isSprinting && shouldAnimateLegs);
        }
    }

    private void UpdateMovementState()
    {
        float targetSpeed = isAiming ? crouchSpeed : walkSpeed;

        if (!isAiming && isMoving)
        {
            if (isSprinting)
            {
                targetSpeed = runSpeed;
            }
            else if (isCrouching)
            {
                targetSpeed = crouchSpeed;
            }
        }

        SetTargetMoveSpeed(targetSpeed);
        cameraController?.SetMovementState(isCrouching, isSprinting);
    }

    private void SetTargetMoveSpeed(float targetSpeed)
    {
        if (Mathf.Approximately(targetMoveSpeed, targetSpeed))
        {
            return;
        }

        targetMoveSpeed = targetSpeed;

        if (speedTransitionCoroutine != null)
        {
            StopCoroutine(speedTransitionCoroutine);
        }

        speedTransitionCoroutine = StartCoroutine(TransitionSpeed(targetSpeed));
    }

    private IEnumerator TransitionSpeed(float targetSpeed)
    {
        float startingSpeed = moveSpeed;
        float elapsedTime = 0f;

        while (elapsedTime <= moveDuration)
        {
            elapsedTime += Time.deltaTime;
            float curveProgress = movementCurve.Evaluate(elapsedTime / moveDuration);
            moveSpeed = Mathf.Lerp(startingSpeed, targetSpeed, curveProgress);
            yield return null;
        }

        moveSpeed = targetSpeed;
        speedTransitionCoroutine = null;
    }

    void FixedUpdate()
    {
        if (playerStats != null && playerStats.IsDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 moveVelocity = new Vector2(smoothMovement.x, smoothMovement.y) * moveSpeed;
        rb.MovePosition(rb.position + (moveVelocity + knockbackVelocity) * Time.fixedDeltaTime);

        if (knockbackVelocity.sqrMagnitude > 0.001f)
        {
            knockbackVelocity = Vector2.Lerp(knockbackVelocity, Vector2.zero, knockbackDecay * Time.fixedDeltaTime);
        }
        else
        {
            knockbackVelocity = Vector2.zero;
        }
    }

    private void OnDestroy()
    {
        PlayerStats.OnPlayerDied -= HandlePlayerDied;

        if (sprintAction != null)
        {
            sprintAction.performed -= HandleSprint;
            sprintAction.canceled -= HandleSprint;
        }

        if (crouchAction != null)
        {
            crouchAction.performed -= HandleCrouch;
            crouchAction.canceled -= HandleCrouch;
        }
    }

    public void OnMove(InputValue value)
    {
        if (playerStats != null && playerStats.IsDead) return;

        rawInput = value.Get<Vector2>();
        isMoving = rawInput.sqrMagnitude > 0f;
        UpdateMovementState();
    }

    public void OnSprint(InputValue value)
    {
        SetSprinting(value.isPressed);
    }

    private void HandleSprint(InputAction.CallbackContext context)
    {
        SetSprinting(context.ReadValueAsButton());
    }

    private void SetSprinting(bool isPressed)
    {
        if (playerStats != null && playerStats.IsDead) return;

        isSprinting = isPressed && isMoving && canSprint && !isCrouching && !isAiming;
        UpdateMovementState();
    }

    public void OnCrouch(InputValue value)
    {
        SetCrouching(value.isPressed);
    }

    private void HandleCrouch(InputAction.CallbackContext context)
    {
        SetCrouching(context.ReadValueAsButton());
    }

    private void SetCrouching(bool isPressed)
    {
        if (playerStats != null && playerStats.IsDead) return;

        isCrouching = isPressed;

        if (isCrouching)
        {
            isSprinting = false;
        }

        UpdateMovementState();
    }

    public void OnFire(InputValue value) { }
    public void OnAim(InputValue value) { }

    private void HandlePlayerDied()
    {
        if (playerStats != null && !playerStats.IsDead) return;

        rawInput = Vector2.zero;
        smoothMovement = Vector3.zero;
        smoothInputVelocity = Vector3.zero;
        knockbackVelocity = Vector2.zero;
        moveSpeed = 0f;
        targetMoveSpeed = 0f;

        isMoving = false;
        isSprinting = false;
        isCrouching = false;
        isAiming = false;

        if (speedTransitionCoroutine != null)
        {
            StopCoroutine(speedTransitionCoroutine);
            speedTransitionCoroutine = null;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        playerStats?.SetStaminaConsumptionActive(false);
        UpdateAnimations();
    }

    private bool isMinigameLocked;

    public void SetMinigameLocked(bool locked)
    {
        isMinigameLocked = locked;
        if (!locked) return;

        rawInput = Vector2.zero;
        smoothMovement = Vector3.zero;
        smoothInputVelocity = Vector3.zero;
        knockbackVelocity = Vector2.zero;
        moveSpeed = 0f;
        targetMoveSpeed = 0f;

        isMoving = false;
        isSprinting = false;
        isCrouching = false;
        isAiming = false;

        if (speedTransitionCoroutine != null)
        {
            StopCoroutine(speedTransitionCoroutine);
            speedTransitionCoroutine = null;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        playerStats?.SetStaminaConsumptionActive(false);
        UpdateAnimations();
    }
}