using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public class PuzzleDoor : MonoBehaviour
{
    [Header("Unlock & Open Behavior")]
    [Tooltip("Check this if the door should start unlocked so you can pass through before a holdout locks it.")]
    [SerializeField] private bool isUnlocked = false;
    [Tooltip("If true, pressing E in range opens the door once unlocked. If false, unlocking opens it immediately.")]
    [SerializeField] private bool requireInteractWhenUnlocked = false;
    [SerializeField] private float interactRange = 2f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("Door Visuals & State")]
    [Tooltip("Child GameObject containing the open door visual.")]
    [SerializeField] private GameObject doorOpenObject;
    [Tooltip("Child GameObject containing the closed door visual.")]
    [SerializeField] private GameObject doorCloseObject;
    [Tooltip("Optional override if the collider is on a specific child. Defaults to this object's BoxCollider2D.")]
    [SerializeField] private BoxCollider2D doorCollider;
    [SerializeField] private bool isOpen = false;

    [Header("Optional Events")]
    [SerializeField] private UnityEvent onDoorUnlocked;
    [SerializeField] private UnityEvent onDoorOpened;
    [SerializeField] private UnityEvent onDoorClosed;
    [SerializeField] private UnityEvent onAttemptWhileLocked;

    private BoxCollider2D col;
    private Transform playerTransform;

    public bool IsUnlocked => isUnlocked;
    public bool IsOpen => isOpen;

    void Awake()
    {
        col = doorCollider != null ? doorCollider : GetComponent<BoxCollider2D>();
        AutoFindDoorVisuals();
    }

    void Start()
    {
        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            playerTransform = pc.transform;
        }
        else
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        if (isUnlocked && !requireInteractWhenUnlocked)
        {
            isOpen = true;
        }
        else if (isOpen && !isUnlocked)
        {
            isOpen = false;
        }

        ApplyVisual();
    }

    void Update()
    {
        if (!requireInteractWhenUnlocked || isOpen) return;

        if (playerTransform == null) return;

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (dist <= interactRange && PressedInteractKey())
        {
            if (isUnlocked)
            {
                OpenDoor();
            }
            else
            {
                onAttemptWhileLocked?.Invoke();
            }
        }
    }

    /// <summary>
    /// Locks and closes this PuzzleDoor for a holdout wave so it cannot be opened until unlocked again.
    /// </summary>
    public void LockAndCloseForHoldout()
    {
        isUnlocked = false;
        isOpen = false;
        ApplyVisual();
        onDoorClosed?.Invoke();
    }

    public void UnlockDoor()
    {
        if (isUnlocked && (!requireInteractWhenUnlocked || isOpen)) return;

        isUnlocked = true;
        onDoorUnlocked?.Invoke();

        if (!requireInteractWhenUnlocked)
        {
            OpenDoor();
        }
    }

    public void OpenDoor()
    {
        if (!isUnlocked || isOpen) return;

        isOpen = true;
        ApplyVisual();
        onDoorOpened?.Invoke();
    }

    public void CloseDoor(bool lockDoor = false)
    {
        if (lockDoor)
        {
            isUnlocked = false;
        }

        isOpen = false;
        ApplyVisual();
        onDoorClosed?.Invoke();
    }

    private bool PressedInteractKey()
    {
        if (Keyboard.current != null && interactKey == KeyCode.E)
        {
            return Keyboard.current.eKey.wasPressedThisFrame;
        }

        return Input.GetKeyDown(interactKey);
    }

    private void AutoFindDoorVisuals()
    {
        if (doorOpenObject == null)
        {
            Transform foundOpen = transform.Find("DoorOpen");
            if (foundOpen != null) doorOpenObject = foundOpen.gameObject;
        }

        if (doorCloseObject == null)
        {
            Transform foundClose = transform.Find("DoorClose");
            if (foundClose != null) doorCloseObject = foundClose.gameObject;
        }
    }

    private void ApplyVisual()
    {
        if (col != null)
        {
            col.isTrigger = isOpen;
        }

        if (doorOpenObject != null) doorOpenObject.SetActive(isOpen);
        if (doorCloseObject != null) doorCloseObject.SetActive(!isOpen);
    }
}