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
    [SerializeField] private float zoomDuration = 0.5f;

    [SerializeField] private AnimationCurve zoomCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private Coroutine zoomCoroutine;
    private float targetCameraSize = -1f;

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = FindAnyObjectByType<CinemachineCamera>();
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
        if (playerCamera == null)
        {
            return;
        }

        float targetSize = isCrouching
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