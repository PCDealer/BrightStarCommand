using NUnit.Framework.Interfaces;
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
    [Tooltip("Child GameObject containing the open door visual.")]
    public GameObject doorOpenObject;
    [Tooltip("Child GameObject containing the closed door visual.")]
    public GameObject doorCloseObject;
    [Tooltip("Optional override if the collider is on a specific child. Defaults to this object's BoxCollider2D.")]
    public BoxCollider2D doorCollider;
    [Tooltip("Check this if the door should start open at the beginning of the scene.")]
    public bool isOpen = false;

    [Tooltip("Optional extra step when you have all required items")]
    public UnityEvent onUnlockedAction;

    [Tooltip("Optional step when missing one or more required items")]
    public UnityEvent onLockedAction;

    private BoxCollider2D col;
    private PlayerHolder playerHolder;
    private bool isLockedDownByHoldout;
    private bool wasOpenBeforeHoldout;

    void Awake()
    {
        col = doorCollider != null ? doorCollider : GetComponent<BoxCollider2D>();
        AutoFindDoorVisuals();
    }

    void Start()
    {
        playerHolder = FindAnyObjectByType<PlayerHolder>();
        ApplyVisual();
    }

    void Update()
    {
        if (playerHolder == null || isLockedDownByHoldout || isOpen) return;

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

    void ApplyVisual()
    {
        if (col != null)
        {
            col.isTrigger = isOpen;
        }

        if (doorOpenObject != null) doorOpenObject.SetActive(isOpen);
        if (doorCloseObject != null) doorCloseObject.SetActive(!isOpen);
    }
}