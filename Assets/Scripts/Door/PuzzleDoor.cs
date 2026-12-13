using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public class PuzzleDoor : MonoBehaviour
{
    [Header("Unlock & Open Behavior")]
    [SerializeField] private bool isUnlocked = false;
    [Tooltip("If true, pressing E in range opens the door once unlocked. If false, unlocking opens it immediately.")]
    [SerializeField] private bool requireInteractWhenUnlocked = false;
    [SerializeField] private float interactRange = 2f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("Door Visuals & State")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private bool isOpen = false;

    [Header("Optional Events")]
    [SerializeField] private UnityEvent onDoorUnlocked;
    [SerializeField] private UnityEvent onDoorOpened;
    [SerializeField] private UnityEvent onAttemptWhileLocked;

    private BoxCollider2D col;
    private SpriteRenderer sr;
    private Transform playerTransform;

    public bool IsUnlocked => isUnlocked;
    public bool IsOpen => isOpen;

    void Awake()
    {
        col = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();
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

    public void UnlockDoor()
    {
        if (isUnlocked) return;

        isUnlocked = true;
        onDoorUnlocked?.Invoke();

        if (!requireInteractWhenUnlocked)
        {
            OpenDoor();
        }
    }

    public void OpenDoor()
    {
        if (isOpen) return;

        isUnlocked = true;
        isOpen = true;
        ApplyVisual();
        onDoorOpened?.Invoke();
    }

    private bool PressedInteractKey()
    {
        if (Keyboard.current != null && interactKey == KeyCode.E)
        {
            return Keyboard.current.eKey.wasPressedThisFrame;
        }

        return Input.GetKeyDown(interactKey);
    }

    private void ApplyVisual()
    {
        if (col != null)
        {
            col.isTrigger = isOpen;
        }

        if (sr == null) return;

        if (isOpen && openSprite != null)
            sr.sprite = openSprite;
        else if (!isOpen && closedSprite != null)
            sr.sprite = closedSprite;
    }
}