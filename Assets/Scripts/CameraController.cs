using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private float defaultCameraSize = 7.5f;
    [SerializeField] private float crouchCameraSize = 6f;
    [SerializeField] private float sprintCameraSize = 8f;
    [SerializeField] private float aimCameraSize = 5.5f;
    [SerializeField] private float zoomDuration = 0.5f;
    [SerializeField, Range(0f, 1f)] private float aimFramingAmount = 0.4f;

    [SerializeField] private AnimationCurve zoomCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private Coroutine zoomCoroutine;
    private float targetCameraSize = -1f;
    private CinemachinePositionComposer positionComposer;
    private Vector3 defaultTargetOffset;
    private Vector3 aimOffsetVelocity;
    private bool isAiming;
    private bool isCrouching;
    private bool isSprinting;

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = FindAnyObjectByType<CinemachineCamera>();
        }

        if (playerCamera != null)
        {
            positionComposer = playerCamera.GetComponent<CinemachinePositionComposer>();
            if (positionComposer != null)
            {
                defaultTargetOffset = positionComposer.TargetOffset;
            }
            else
            {
                Debug.LogWarning("Aim framing requires a CinemachinePositionComposer on the player camera.", this);
            }
        }
    }

    public Vector3 GetMouseWorldPosition()
    {
        if (Camera.main == null || Mouse.current == null)
        {
            return Vector3.zero;
        }

        return Camera.main.ScreenToWorldPoint(Mouse.current.position.value);
    }

    // Set the camera size based on the player's movement state
    public void SetMovementState(bool isCrouching, bool isSprinting)
    {
        this.isCrouching = isCrouching;
        this.isSprinting = isSprinting;
        UpdateCameraSize();
    }

    public void SetAiming(bool isAiming)
    {
        if (this.isAiming == isAiming)
        {
            return;
        }

        this.isAiming = isAiming;
        UpdateCameraSize();
    }

    public void UpdateAimFraming(Transform playerTransform, Vector3 pointerPosition, bool isAiming)
    {
        if (positionComposer == null || playerTransform == null)
        {
            return;
        }

        Vector3 targetOffset = defaultTargetOffset;
        if (isAiming)
        {
            Vector3 worldOffset = (pointerPosition - playerTransform.position) * aimFramingAmount;
            targetOffset += playerTransform.InverseTransformDirection(worldOffset);
        }

        positionComposer.TargetOffset = Vector3.SmoothDamp(
            positionComposer.TargetOffset,
            targetOffset,
            ref aimOffsetVelocity, 0
        );
    }

    private void UpdateCameraSize()
    {
        float targetSize = isAiming
            ? aimCameraSize
            : isCrouching
                ? crouchCameraSize
                : isSprinting
                    ? sprintCameraSize
                    : defaultCameraSize;

        TransitionCameraSize(targetSize);
    }

    // Transition the camera size smoothly to the target size
    public void TransitionCameraSize(float targetSize)
    {
        if (playerCamera == null || Mathf.Approximately(targetCameraSize, targetSize))
        {
            return;
        }

        targetCameraSize = targetSize;

        if (zoomCoroutine != null)
        {
            StopCoroutine(zoomCoroutine);
        }

        zoomCoroutine = StartCoroutine(AnimateZoom(targetSize));
    }

    // Coroutine to animate the camera zoom
    private IEnumerator AnimateZoom(float targetSize)
    {
        float startingSize = playerCamera.Lens.OrthographicSize;
        float elapsedTime = 0f;

        while (elapsedTime <= zoomDuration)
        {
            elapsedTime += Time.deltaTime;
            float curveProgress = zoomCurve.Evaluate(elapsedTime / zoomDuration);
            playerCamera.Lens.OrthographicSize = Mathf.Lerp(startingSize, targetSize, curveProgress);
            yield return null; 
        }

        playerCamera.Lens.OrthographicSize = targetSize;
        zoomCoroutine = null;
    }
}