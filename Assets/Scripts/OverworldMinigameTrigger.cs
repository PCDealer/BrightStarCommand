using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class OverworldMinigameTrigger : MonoBehaviour
{
    [Header("Interaction Range & Player")]
    public float interactRange = 2.2f;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Color gizmoColor = Color.cyan;

    [Header("This Object's Minigame")]
    [SerializeField] private GameObject minigameCanvas; // Starts unchecked in scene
    [SerializeField] private CablePuzzleStandalone cablePuzzle;

    [Header("Completion Tasks (Runs After Puzzle Completes)")]
    [SerializeField] private List<GameObject> objectsToEnableOnComplete = new List<GameObject>();
    [SerializeField] private List<GameObject> objectsToDisableOnComplete = new List<GameObject>();
    [SerializeField] private float extraDelayBeforeTasks = 0f;
    [SerializeField] private bool disableTriggerAfterComplete = true;
    [SerializeField] private UnityEvent onPuzzleCompletedTasks;

    public bool HasCompleted { get; private set; }

    private bool isSubscribed;
    private Coroutine completionRoutine;

    void Awake()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        if (cablePuzzle == null && minigameCanvas != null)
        {
            cablePuzzle = minigameCanvas.GetComponentInChildren<CablePuzzleStandalone>(true);
        }
    }

    void OnEnable()
    {
        SubscribeToPuzzle();
    }

    void OnDisable()
    {
        UnsubscribeFromPuzzle();
        if (completionRoutine != null)
        {
            StopCoroutine(completionRoutine);
            completionRoutine = null;
        }
    }

    private void SubscribeToPuzzle()
    {
        if (cablePuzzle == null || isSubscribed) return;
        cablePuzzle.OnCompleted += HandlePuzzleCompleted;
        isSubscribed = true;
    }

    private void UnsubscribeFromPuzzle()
    {
        if (cablePuzzle == null || !isSubscribed) return;
        cablePuzzle.OnCompleted -= HandlePuzzleCompleted;
        isSubscribed = false;
    }

    void Update()
    {
        if (HasCompleted) return;

        // Backup check in case IsCompleted turned true while unsubscribed
        if (cablePuzzle != null && cablePuzzle.IsCompleted && completionRoutine == null)
        {
            HandlePuzzleCompleted();
            return;
        }

        if (minigameCanvas != null && minigameCanvas.activeInHierarchy)
        {
            return;
        }

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null) playerTransform = playerObj.transform;
            if (playerTransform == null) return;
        }

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (dist <= interactRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            ShowMinigameCanvas();
        }
    }

    public void ShowMinigameCanvas()
    {
        if (HasCompleted) return;

        if (cablePuzzle != null)
        {
            SubscribeToPuzzle();
        }

        if (minigameCanvas != null)
        {
            minigameCanvas.SetActive(true);
        }

        if (cablePuzzle != null)
        {
            cablePuzzle.ResetPuzzle(false);
        }
    }

    private void HandlePuzzleCompleted()
    {
        if (HasCompleted || completionRoutine != null) return;
        completionRoutine = StartCoroutine(RunCompletionTasks());
    }

    private IEnumerator RunCompletionTasks()
    {
        if (extraDelayBeforeTasks > 0f)
        {
            yield return new WaitForSeconds(extraDelayBeforeTasks);
        }

        HasCompleted = true;
        completionRoutine = null;

        foreach (GameObject go in objectsToEnableOnComplete)
        {
            if (go != null) go.SetActive(true);
        }

        foreach (GameObject go in objectsToDisableOnComplete)
        {
            if (go != null) go.SetActive(false);
        }

        onPuzzleCompletedTasks?.Invoke();

        if (disableTriggerAfterComplete)
        {
            enabled = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}