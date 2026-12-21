using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class ScrewItem : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Unscrew Settings")]
    [SerializeField] private float holdDuration = 3f;
    [SerializeField] private float spinSpeed = 720f;
    [SerializeField] private float fallDistance = 250f;
    [SerializeField] private float fallSpeed = 600f;

    public event Action<ScrewItem> OnScrewRemoved;

    private RectTransform rectTransform;
    private float holdTimer;
    private bool isHolding;
    private bool isRemoved;
    private bool isFalling;
    private Vector2 initialAnchoredPos;
    private Quaternion initialRotation;

    public bool IsRemoved => isRemoved;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            initialAnchoredPos = rectTransform.anchoredPosition;
            initialRotation = rectTransform.localRotation;
        }
    }

    public void ResetScrew()
    {
        holdTimer = 0f;
        isHolding = false;
        isRemoved = false;
        isFalling = false;
        gameObject.SetActive(true);

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = initialAnchoredPos;
            rectTransform.localRotation = initialRotation;
        }
    }

    void Update()
    {
        if (isRemoved || rectTransform == null) return;

        if (isFalling)
        {
            rectTransform.anchoredPosition += Vector2.down * (fallSpeed * Time.deltaTime);
            if (rectTransform.anchoredPosition.y <= initialAnchoredPos.y - fallDistance)
            {
                isFalling = false;
                isRemoved = true;
                gameObject.SetActive(false);
                OnScrewRemoved?.Invoke(this);
            }
            return;
        }

        if (isHolding)
        {
            holdTimer += Time.deltaTime;
            rectTransform.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);

            if (holdTimer >= holdDuration)
            {
                isHolding = false;
                isFalling = true;
            }
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isRemoved || isFalling) return;
        isHolding = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isHolding = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHolding = false;
    }
}