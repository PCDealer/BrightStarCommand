using System;
using UnityEngine;

public class PanelDoorDrop : MonoBehaviour
{
    [SerializeField] private float dropDistance = 550f;
    [SerializeField] private float dropSpeed = 900f;

    public event Action OnDoorOpened;

    private RectTransform rectTransform;
    private Vector2 closedAnchoredPos;
    private bool isDropping;
    private bool hasOpened;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        closedAnchoredPos = rectTransform.anchoredPosition;
    }

    public void ResetDoor()
    {
        isDropping = false;
        hasOpened = false;
        gameObject.SetActive(true);
        rectTransform.anchoredPosition = closedAnchoredPos;
    }

    public void DropDoor()
    {
        if (hasOpened) return;
        isDropping = true;
    }

    void Update()
    {
        if (!isDropping || hasOpened) return;

        rectTransform.anchoredPosition += Vector2.down * (dropSpeed * Time.deltaTime);

        if (rectTransform.anchoredPosition.y <= closedAnchoredPos.y - dropDistance)
        {
            rectTransform.anchoredPosition = new Vector2(closedAnchoredPos.x, closedAnchoredPos.y - dropDistance);
            isDropping = false;
            hasOpened = true;
            gameObject.SetActive(false);
            OnDoorOpened?.Invoke();
        }
    }
}