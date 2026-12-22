using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class RegularDoor : MonoBehaviour
{
    [Header("Hinge / Pivot")]
    [Tooltip("The Transform to rotate around its position (leave empty to rotate this GameObject).")]
    [SerializeField] private Transform hingePivot;
    [Tooltip("Optional door collider to toggle isTrigger while open so the player can walk through.")]
    [SerializeField] private BoxCollider2D doorCollider;

    [Header("Rotation Settings (Z Axis for 2D)")]
    [SerializeField] private float closedAngle = 0f;
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float swingSpeed = 6f;

    [Header("Door Visuals (Optional Children)")]
    [Tooltip("Optional child GameObject containing the open door visual.")]
    [SerializeField] private GameObject doorOpenObject;
    [Tooltip("Optional child GameObject containing the closed door visual.")]
    [SerializeField] private GameObject doorCloseObject;

    [Header("Interaction")]
    [SerializeField] private float interactRange = 2f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Color gizmoColor = Color.yellow;

    [Header("State & Optional Events")]
    [SerializeField] private bool isOpen = false;
    [SerializeField] private UnityEvent onDoorOpened;
    [SerializeField] private UnityEvent onDoorClosed;

    public bool IsOpen => isOpen;

    private float targetAngle;
    private float currentAngle;

    void Awake()
    {
        if (hingePivot == null)
        {
            hingePivot = transform;
        }

        if (doorCollider == null)
        {
            doorCollider = GetComponentInChildren<BoxCollider2D>();
        }

        AutoFindDoorVisuals();

        if (playerTransform == null)
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null)
            {
                playerTransform = pc.transform;
            }
            else
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
                if (playerObj != null) playerTransform = playerObj.transform;
            }
        }

        currentAngle = isOpen ? openAngle : closedAngle;
        targetAngle = currentAngle;
        ApplyRotation(currentAngle);
        ApplyCollider();
        ApplyVisual();
    }

    void Update()
    {
        // Smoothly rotate the hinge toward targetAngle
        if (!Mathf.Approximately(currentAngle, targetAngle))
        {
            currentAngle = Mathf.Lerp(currentAngle, targetAngle, Time.deltaTime * swingSpeed);

            if (Mathf.Abs(currentAngle - targetAngle) < 0.1f)
            {
                currentAngle = targetAngle;
            }

            ApplyRotation(currentAngle);
        }

        if (playerTransform == null) return;

        float dist = Vector2.Distance(hingePivot.position, playerTransform.position);
        if (dist <= interactRange && PressedInteractKey())
        {
            ToggleDoor();
        }
    }

    public void ToggleDoor()
    {
        if (isOpen)
        {
            CloseDoor();
        }
        else
        {
            OpenDoor();
        }
    }

    public void OpenDoor()
    {
        isOpen = true;
        targetAngle = openAngle;
        ApplyCollider();
        ApplyVisual();
        onDoorOpened?.Invoke();
    }

    public void CloseDoor()
    {
        isOpen = false;
        targetAngle = closedAngle;
        ApplyCollider();
        ApplyVisual();
        onDoorClosed?.Invoke();
    }

    private void ApplyRotation(float zAngle)
    {
        Vector3 euler = hingePivot.localEulerAngles;
        hingePivot.localEulerAngles = new Vector3(euler.x, euler.y, zAngle);
    }

    private void ApplyCollider()
    {
        if (doorCollider != null)
        {
            doorCollider.isTrigger = isOpen;
        }
    }

    private void AutoFindDoorVisuals()
    {
        if (doorOpenObject == null)
        {
            Transform foundOpen = transform.Find("DoorOpen");
            if (foundOpen == null && hingePivot != null) foundOpen = hingePivot.Find("DoorOpen");
            if (foundOpen != null) doorOpenObject = foundOpen.gameObject;
        }

        if (doorCloseObject == null)
        {
            Transform foundClose = transform.Find("DoorClose");
            if (foundClose == null && hingePivot != null) foundClose = hingePivot.Find("DoorClose");
            if (foundClose != null) doorCloseObject = foundClose.gameObject;
        }
    }

    private void ApplyVisual()
    {
        if (doorOpenObject != null) doorOpenObject.SetActive(isOpen);
        if (doorCloseObject != null) doorCloseObject.SetActive(!isOpen);
    }

    private bool PressedInteractKey()
    {
        if (Keyboard.current != null && interactKey == KeyCode.E)
        {
            return Keyboard.current.eKey.wasPressedThisFrame;
        }

        return Input.GetKeyDown(interactKey);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        Vector3 center = hingePivot != null ? hingePivot.position : transform.position;
        Gizmos.DrawWireSphere(center, interactRange);
    }
}