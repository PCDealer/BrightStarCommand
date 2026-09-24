using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 7f;
    [SerializeField] private float runSpeed = 10f;
    [SerializeField] private float movementDamping = 0.1f;
    [SerializeField] private float turnSpeed = 720f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField] private float staminaConsumptionRate = 100f;

    [SerializeField] private float moveDuration = 0.5f;
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Sliding Settings")]
    [SerializeField] private float slideStaminaThreshold = 25f;
    [SerializeField] private float slideSpeed = 14f;
    [SerializeField] private float slideDuration = 0.75f;
    [SerializeField] private AnimationCurve slideSpeedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    Rigidbody2D rb;

    private PlayerInput playerInput;
    private PlayerStats playerStats;
    private InputAction sprintAction;
    private InputAction crouchAction;
    private CameraController cameraController;

    private bool isMoving = false;
    private bool isSprinting = false;
    private bool isCrouching = false;
    private bool isSliding = false;
    private bool canSprint = true;

    private Vector2 rawInput;
    private Vector3 smoothMovement;
    private Vector3 smoothInputVelocity;
    private Coroutine speedTransitionCoroutine;
    private Coroutine slideCoroutine;

    private float moveSpeed;
    private float targetMoveSpeed;
    private float currentSlideSpeed;
    private Vector2 slideDirection;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        playerInput = GetComponent<PlayerInput>();
        playerStats = GetComponent<PlayerStats>();
        cameraController = FindAnyObjectByType<CameraController>();

        sprintAction = playerInput.actions.FindAction("Player/Sprint", true);
        crouchAction = playerInput.actions.FindAction("Player/Crouch", true);

        sprintAction.actionMap.Enable();
        crouchAction.actionMap.Enable();

        sprintAction.performed += HandleSprint;
        sprintAction.canceled += HandleSprint;
        crouchAction.performed += HandleCrouch;
        crouchAction.canceled += HandleCrouch;
    }
    
    // Update is called once per frame
    void Update()
    {
        //Player Rotation
        Vector3 mousePos = cameraController != null
            ? cameraController.GetMouseWorldPosition()
            : transform.position;
        Vector2 direction = mousePos - transform.position;
        
        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);

        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);

        //Player Movement
        Vector3 targetInput = new Vector3(rawInput.x, rawInput.y, 0f).normalized;
        smoothMovement = Vector3.SmoothDamp(smoothMovement, targetInput, ref smoothInputVelocity, movementDamping);

        canSprint = playerStats != null && playerStats.HasStamina;

        if (isSprinting && !canSprint)
        {
            isSprinting = false;
            UpdateMovementState();
        }

        if (isSprinting && isMoving)
        {
            playerStats.ConsumeStamina(staminaConsumptionRate * Time.deltaTime);
        }

    }

    // Update the movement state based on input and stamina
    private void UpdateMovementState()
    {
        if (isSliding)
        {
            return;
        }

        float targetSpeed = walkSpeed;

        if (isMoving)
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

    private void StartSlide()
    {
        isSliding = true;
        isSprinting = false;
        slideDirection = rawInput.normalized;
        currentSlideSpeed = slideSpeed;

        if (speedTransitionCoroutine != null)
        {
            StopCoroutine(speedTransitionCoroutine);
            speedTransitionCoroutine = null;
        }

        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
        }

        slideCoroutine = StartCoroutine(Slide());
        cameraController?.SetMovementState(true, false);
    }

    private IEnumerator Slide()
    {
        float elapsedTime = 0f;

        while (elapsedTime < slideDuration && isSliding)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / slideDuration);
            float curveValue = slideSpeedCurve.Evaluate(progress);
            currentSlideSpeed = Mathf.Lerp(slideSpeed, 0f, curveValue);
            yield return null;
        }

        if (isSliding)
        {
            StopSlide();
        }
    }

    private void StopSlide()
    {
        isSliding = false;
        currentSlideSpeed = 0f;
        slideCoroutine = null;
        UpdateMovementState();
    }

    // Set the target move speed and start the transition coroutine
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

    // Coroutine to smoothly transition the move speed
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
        if (isSliding)
        {
            rb.MovePosition(rb.position + slideDirection * currentSlideSpeed * Time.fixedDeltaTime);
            return;
        }

        rb.MovePosition(rb.position + new Vector2(smoothMovement.x, smoothMovement.y) * moveSpeed * Time.fixedDeltaTime);
    }

    private void OnDestroy()
    {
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

        if (!isSliding)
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
        isSprinting = isPressed && canSprint && !isCrouching;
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
            && isMoving
            && playerStats != null
            && playerStats.CurrentStamina >= slideStaminaThreshold;

        isCrouching = isPressed;

        if (shouldStartSlide)
        {
            StartSlide();
            return;
        }

        if (!isCrouching && isSliding)
        {
            StopSlide();
            return;
        }

        if (isCrouching)
        {
            isSprinting = false;
        }

        UpdateMovementState();
    }

    public void OnAttack(InputValue value)
    {
        // Implement attack logic here
        Debug.Log("Mouse Position: " + cameraController.GetMouseWorldPosition());
    }

    public void OnSecondary(InputValue value)
    {
        // Implement aiming action logic here
    }
}
