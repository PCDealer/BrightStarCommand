using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal; // ADDED for Light2D

[RequireComponent(typeof(SlideController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 7f;
    [SerializeField] private float runSpeed = 10f;
    [SerializeField] private float movementDamping = 0.1f;
    [SerializeField] private float turnSpeed = 720f;
    [SerializeField] private Transform bodyTransform;
    [SerializeField] private float bodyRotationDamping = 0.08f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField] private float moveDuration = 0.5f;
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    // ADDED: Aim light settings
    [Header("Aim Light")]
    [SerializeField] private Light2D aimLight;
    [SerializeField] private float normalLightScale = 1f;
    [SerializeField] private float aimLightScale = 1.6f;
    [SerializeField] private float lightLerpSpeed = 8f;

    Rigidbody2D rb;

    private PlayerInput playerInput;
    private PlayerStats playerStats;
    private InputAction sprintAction;
    private InputAction crouchAction;
    private InputAction aimAction;
    private CameraController cameraController;
    private SlideController slideController;
    private KickController kickController;

    private bool isMoving = false;
    private bool isSprinting = false;
    private bool isCrouching = false;
    private bool canSprint = true;

    private Vector2 rawInput;
    private Vector3 smoothMovement;
    private Vector3 smoothInputVelocity;
    private Coroutine speedTransitionCoroutine;
    private float moveSpeed;
    private float targetMoveSpeed;
    private float currentBodyAimAngle;
    private float bodyAimAngleVelocity;
    private float bodyBaseAngle;
    private bool isAiming;

    // ADDED: current target scale for the aim light
    private float targetLightScale;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        playerInput = GetComponent<PlayerInput>();
        playerStats = GetComponent<PlayerStats>();
        cameraController = FindAnyObjectByType<CameraController>();
        slideController = GetComponent<SlideController>();
        kickController = GetComponent<KickController>();

        if (slideController == null)
        {
            slideController = gameObject.AddComponent<SlideController>();
        }
        slideController.SlideEnded += UpdateMovementState;

        if (bodyTransform == null)
        {
            SpriteRenderer bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            bodyTransform = bodyRenderer != null ? bodyRenderer.transform : null;
        }

        if (bodyTransform != null)
        {
            bodyBaseAngle = bodyTransform.localEulerAngles.z;
        }

        sprintAction = playerInput.actions.FindAction("Player/Sprint", true);
        crouchAction = playerInput.actions.FindAction("Player/Crouch", true);
        aimAction = playerInput.actions.FindAction("Player/Aim", true);

        sprintAction.actionMap.Enable();
        crouchAction.actionMap.Enable();

        sprintAction.performed += HandleSprint;
        sprintAction.canceled += HandleSprint;
        crouchAction.performed += HandleCrouch;
        crouchAction.canceled += HandleCrouch;

        // ADDED: initialize aim light target scale
        if (aimLight != null)
        {
            targetLightScale = normalLightScale;
            aimLight.transform.localScale = new Vector3(normalLightScale, normalLightScale, aimLight.transform.localScale.z);
        }
    }

    void Update()
    {
        bool aimPressed = aimAction != null && aimAction.IsPressed();
        if (aimPressed != isAiming)
        {
            isAiming = aimPressed;
            if (isAiming)
            {
                isSprinting = false;
            }

            // ADDED: toggle aim light target on aim state change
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

        if (!isAiming)
        {
            // Player rotation follows movement unless the pointer would exceed the body's aim range.
            Vector2 movementDirection = new Vector2(smoothMovement.x, smoothMovement.y);
            float targetRootAngle = transform.eulerAngles.z;
            if (movementDirection.sqrMagnitude > 0.001f)
            {
                targetRootAngle = Mathf.Atan2(movementDirection.y, movementDirection.x) * Mathf.Rad2Deg - 90f;
            }

            if (bodyTransform != null && pointerDirection.sqrMagnitude > 0.001f)
            {
                float pointerWorldAngle = Mathf.Atan2(pointerDirection.y, pointerDirection.x) * Mathf.Rad2Deg - 90f;
                float pointerOffset = Mathf.DeltaAngle(targetRootAngle + bodyBaseAngle, pointerWorldAngle);
                targetRootAngle += pointerOffset - Mathf.Clamp(pointerOffset, -45f, 45f);
            }

            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetRootAngle);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        if (bodyTransform != null && pointerDirection.sqrMagnitude > 0.001f)
        {
            Vector2 localPointerDirection = transform.InverseTransformDirection(pointerDirection);
            float pointerAngle = Mathf.Atan2(-localPointerDirection.x, localPointerDirection.y) * Mathf.Rad2Deg;
            float targetBodyAimAngle = Mathf.Clamp(Mathf.DeltaAngle(bodyBaseAngle, pointerAngle), -45f, 45f);
            currentBodyAimAngle = Mathf.SmoothDampAngle(
                currentBodyAimAngle,
                targetBodyAimAngle,
                ref bodyAimAngleVelocity,
                bodyRotationDamping);
            bodyTransform.localRotation = Quaternion.Euler(0f, 0f, bodyBaseAngle + currentBodyAimAngle);
        }

        // ADDED: smoothly enlarge/shrink the freeform aim light
        if (aimLight != null)
        {
            Vector3 currentScale = aimLight.transform.localScale;
            float nextScale = Mathf.Lerp(currentScale.x, targetLightScale, lightLerpSpeed * Time.deltaTime);
            aimLight.transform.localScale = new Vector3(nextScale, nextScale, currentScale.z);
        }

        //Player Movement
        Vector3 targetInput = new Vector3(rawInput.x, rawInput.y, 0f).normalized;
        smoothMovement = Vector3.SmoothDamp(smoothMovement, targetInput, ref smoothInputVelocity, movementDamping);

        canSprint = playerStats != null && playerStats.HasStamina;

        if (isSprinting && !canSprint)
        {
            isSprinting = false;
            UpdateMovementState();
        }

        playerStats?.SetStaminaConsumptionActive(isSprinting && isMoving);
    }

    private void UpdateMovementState()
    {
        if (slideController.IsSliding)
        {
            return;
        }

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
        if (slideController.IsSliding)
        {
            return;
        }

        rb.MovePosition(rb.position + new Vector2(smoothMovement.x, smoothMovement.y) * moveSpeed * Time.fixedDeltaTime);
    }

    private void OnDestroy()
    {
        if (slideController != null)
        {
            slideController.SlideEnded -= UpdateMovementState;
        }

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
        rawInput = value.Get<Vector2>();
        isMoving = rawInput.sqrMagnitude > 0f;

        if (!slideController.IsSliding)
        {
            UpdateMovementState();
        }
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
        isSprinting = isPressed && canSprint && !isCrouching && !isAiming;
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
        bool shouldStartSlide = isPressed
            && !isCrouching
            && isSprinting
            && isMoving;

        isCrouching = isPressed;

        if (shouldStartSlide && playerStats != null
            && slideController.TryStartSlide(rawInput, playerStats.CurrentStamina))
        {
            isSprinting = false;
            if (speedTransitionCoroutine != null)
            {
                StopCoroutine(speedTransitionCoroutine);
                speedTransitionCoroutine = null;
            }
            cameraController?.SetMovementState(true, false);
            return;
        }

        if (!isCrouching && slideController.IsSliding)
        {
            slideController.StopSlide();
            return;
        }

        if (isCrouching)
        {
            isSprinting = false;
        }

        UpdateMovementState();
    }

    public void OnInteract(InputValue value)
    {
        if (value.isPressed && kickController != null)
        {
            kickController.ExecuteKick();
        }
    }

    public void OnFire(InputValue value)
    {

    }

    public void OnAim(InputValue value)
    {

    }
}