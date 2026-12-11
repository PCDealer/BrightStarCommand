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

    [Header("Door State")]
    public bool isOpen = false;

    [Tooltip("Optional extra step when you have all required items")]
    public UnityEvent onUnlockedAction;

    [Tooltip("Optional step when missing one or more required items")]
    public UnityEvent onLockedAction;

    private BoxCollider2D col;
    private PlayerHolder playerHolder;

    void Awake()
    {
        col = GetComponent<BoxCollider2D>();
    }

    void Start()
    {
        playerHolder = FindAnyObjectByType<PlayerHolder>();
        ApplyColliderState();
    }

    void Update()
    {
        if (playerHolder == null) return;

        float dist = Vector2.Distance(transform.position, playerHolder.transform.position);
        if (dist <= interactRange && PressedInteractKey())
        {
            if (playerHolder.HasAllItems(requiredItems))
            {
                // IF player has every required item -> open door & run next step
                isOpen = true;
                ApplyColliderState();
                onUnlockedAction?.Invoke();
            }
            else
            {
                // ELSE -> do not open
                onLockedAction?.Invoke();
            }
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

    void ApplyColliderState()
    {
        col.isTrigger = isOpen;
    }
}