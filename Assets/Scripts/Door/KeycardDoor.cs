using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public class KeycardDoor : MonoBehaviour
{
    [Header("Required Items (Any Amount)")]
    public List<ItemData> requiredItems = new List<ItemData>();

    [Header("Interaction")]
    public float interactRange = 2f;
    public KeyCode interactKey = KeyCode.E;

    [Header("Door Visuals & State")]
    public Sprite closedSprite;
    public Sprite openSprite;
    public bool isOpen = false;

    [Tooltip("Optional extra step when you have all required items")]
    public UnityEvent onUnlockedAction;

    [Tooltip("Optional step when missing one or more required items")]
    public UnityEvent onLockedAction;

    private BoxCollider2D col;
    private SpriteRenderer sr;
    private PlayerHolder playerHolder;
    private bool isLockedDownByHoldout;
    private bool wasOpenBeforeHoldout;

    void Awake()
    {
        col = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        playerHolder = FindAnyObjectByType<PlayerHolder>();
        ApplyVisual();
    }

    void Update()
    {
        if (playerHolder == null || isLockedDownByHoldout) return;

        float dist = Vector2.Distance(transform.position, playerHolder.transform.position);
        if (dist <= interactRange && PressedInteractKey())
        {
            if (playerHolder.HasAllItems(requiredItems))
            {
                // IF player has every required item -> open door & run next step
                isOpen = true;
                ApplyVisual();
                onUnlockedAction?.Invoke();
            }
            else
            {
                // ELSE -> do not open
                onLockedAction?.Invoke();
            }
        }
    }

    public void ForceCloseForHoldout()
    {
        wasOpenBeforeHoldout = isOpen;
        isLockedDownByHoldout = true;
        isOpen = false;
        ApplyVisual();
    }

    public void ReleaseHoldoutLock(bool reopenIfWasOpen = true)
    {
        isLockedDownByHoldout = false;
        if (reopenIfWasOpen && wasOpenBeforeHoldout)
        {
            isOpen = true;
            ApplyVisual();
        }
    }

    private bool PressedInteractKey()
    {
        if (Keyboard.current != null && interactKey == KeyCode.E)
        {
            return Keyboard.current.eKey.wasPressedThisFrame;
        }

        return Input.GetKeyDown(interactKey);
    }

    void ApplyVisual()
    {
        col.isTrigger = isOpen;
        if (sr == null) return;

        if (isOpen && openSprite != null) sr.sprite = openSprite;
        else if (!isOpen && closedSprite != null) sr.sprite = closedSprite;
    }
}