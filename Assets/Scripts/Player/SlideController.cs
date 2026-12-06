using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SlideController : MonoBehaviour
{
    [Header("Sliding Settings")]
    [SerializeField] private float maxStaminaTreshold = 25f;
    [SerializeField] private float minStaminaTreshold = 75f;
    [SerializeField] private float slideSpeed = 14f;
    [SerializeField] private float slideDuration = 0.75f;
    [SerializeField] private AnimationCurve slideSpeedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private Rigidbody2D rb;
    private Coroutine slideCoroutine;
    private Vector2 slideDirection;
    private float currentSlideSpeed;

    public bool IsSliding { get; private set; }
    public event Action SlideEnded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public bool TryStartSlide(Vector2 direction, float currentStamina)
    {
        if (IsSliding || currentStamina > maxStaminaTreshold || currentStamina < minStaminaTreshold || direction.sqrMagnitude <= 0f)
        {
            return false;
        }

        IsSliding = true;
        slideDirection = direction.normalized;
        currentSlideSpeed = slideSpeed;
        slideCoroutine = StartCoroutine(Slide());
        return true;
    }

    public void StopSlide()
    {
        if (!IsSliding)
        {
            return;
        }

        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
            slideCoroutine = null;
        }

        IsSliding = false;
        currentSlideSpeed = 0f;
        SlideEnded?.Invoke();
    }

    private IEnumerator Slide()
    {
        float elapsedTime = 0f;

        while (elapsedTime < slideDuration && IsSliding)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / slideDuration);
            currentSlideSpeed = Mathf.Lerp(slideSpeed, 0f, slideSpeedCurve.Evaluate(progress));
            yield return null;
        }

        slideCoroutine = null;
        StopSlide();
    }

    private void FixedUpdate()
    {
        if (IsSliding)
        {
            rb.MovePosition(rb.position + slideDirection * currentSlideSpeed * Time.fixedDeltaTime);
        }
    }
}