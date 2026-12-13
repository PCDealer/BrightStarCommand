using System;
using System.Collections.Generic;
using UnityEngine;

public class PanelDoorDrop : MonoBehaviour
{
    [Header("Required Screws (Drag Screws Here)")]
    [SerializeField] private List<ScrewItem> requiredScrews = new List<ScrewItem>();

    [Header("Door Drop Settings")]
    [SerializeField] private float dropDistance = 550f;
    [SerializeField] private float dropSpeed = 900f;

    public event Action OnDoorOpened;
    public bool IsOpened => hasOpened;

    private RectTransform rectTransform;
    private Vector2 closedAnchoredPos;
    private bool isDropping;
    private bool hasOpened;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            closedAnchoredPos = rectTransform.anchoredPosition;
        }
    }

    void OnEnable()
    {
        if (!hasOpened)
        {
            ResetDoorAndScrews();
        }
    }

    void OnDisable()
    {
        UnsubscribeFromScrews();
    }

    public void ResetDoorAndScrews()
    {
        UnsubscribeFromScrews();

        isDropping = false;
        hasOpened = false;
        gameObject.SetActive(true);

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = closedAnchoredPos;
        }

        bool anyScrewAssigned = false;

        foreach (ScrewItem screw in requiredScrews)
        {
            if (screw == null) continue;
            anyScrewAssigned = true;
            screw.ResetScrew();
            screw.OnScrewRemoved += HandleScrewRemoved;
        }

        // If no screws were assigned in the Inspector, open right away
        if (!anyScrewAssigned)
        {
            DropDoor();
        }
    }

    private void UnsubscribeFromScrews()
    {
        foreach (ScrewItem screw in requiredScrews)
        {
            if (screw != null)
            {
                screw.OnScrewRemoved -= HandleScrewRemoved;
            }
        }
    }

    private void HandleScrewRemoved(ScrewItem removedScrew)
    {
        if (hasOpened || isDropping) return;

        foreach (ScrewItem screw in requiredScrews)
        {
            if (screw != null && !screw.IsRemoved)
            {
                return;
            }
        }

        DropDoor();
    }

    public void DropDoor()
    {
        if (hasOpened) return;
        isDropping = true;
    }

    void Update()
    {
        if (!isDropping || hasOpened) return;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition += Vector2.down * (dropSpeed * Time.deltaTime);

            if (rectTransform.anchoredPosition.y <= closedAnchoredPos.y - dropDistance)
            {
                rectTransform.anchoredPosition = new Vector2(closedAnchoredPos.x, closedAnchoredPos.y - dropDistance);
                FinishDoorOpen();
            }
        }
        else
        {
            FinishDoorOpen();
        }
    }

    private void FinishDoorOpen()
    {
        isDropping = false;
        hasOpened = true;
        UnsubscribeFromScrews();
        gameObject.SetActive(false);
        OnDoorOpened?.Invoke();
    }
}