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
    [SerializeField] private BombMinigameStandalone bombMinigame;

    [Header("Completion Tasks (Runs After Puzzle Completes)")]
    [SerializeField] private List<GameObject> objectsToEnableOnComplete = new List<GameObject>();
    [SerializeField] private List<GameObject> objectsToDisableOnComplete = new List<GameObject>();
    [SerializeField] private MinigameWaveAndDoorSequence waveSequenceToStart;
    [SerializeField] private float extraDelayBeforeTasks = 0f;
    [SerializeField] private bool disableTriggerAfterComplete = true;
    [SerializeField] private UnityEvent onPuzzleCompletedTasks;

    public bool HasCompleted { get; private set; }

    private bool isSubscribedToCable;
    private bool isSubscribedToBomb;
    private bool isActiveSession;
    private Coroutine completionRoutine;

    void Awake()
    {
        TryResolveReferences();
    }

    void OnEnable()
    {
        TryResolveReferences();
        SubscribeToPuzzles();
    }

    void OnDisable()
    {
        UnsubscribeFromPuzzles();
        if (completionRoutine != null)
        {
            StopCoroutine(completionRoutine);
            completionRoutine = null;
        }
    }

    private void TryResolveReferences()
    {
        if (playerTransform == null && !string.IsNullOrEmpty(playerTag))
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        if (minigameCanvas != null)
        {
            if (cablePuzzle == null)
            {
                cablePuzzle = minigameCanvas.GetComponentInChildren<CablePuzzleStandalone>(true);
            }

            if (bombMinigame == null)
            {
                bombMinigame = minigameCanvas.GetComponentInChildren<BombMinigameStandalone>(true);
            }
        }
    }

    private void SubscribeToPuzzles()
    {
        if (cablePuzzle != null && !isSubscribedToCable)
        {
            cablePuzzle.OnCompleted += HandlePuzzleCompleted;
            isSubscribedToCable = true;
        }

        if (bombMinigame != null && !isSubscribedToBomb)
        {
            bombMinigame.OnCompleted += HandlePuzzleCompleted;
            isSubscribedToBomb = true;
        }
    }

    private void UnsubscribeFromPuzzles()
    {
        if (cablePuzzle != null && isSubscribedToCable)
        {
            cablePuzzle.OnCompleted -= HandlePuzzleCompleted;
            isSubscribedToCable = false;
        }

        if (bombMinigame != null && isSubscribedToBomb)
        {
            bombMinigame.OnCompleted -= HandlePuzzleCompleted;
            isSubscribedToBomb = false;
        }
    }

    void Update()
    {
        if (HasCompleted) return;

        if (minigameCanvas != null && minigameCanvas.activeInHierarchy)
        {
            return;
        }

        isActiveSession = false;

        if (playerTransform == null)
        {
            TryResolveReferences();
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

        TryResolveReferences();
        isActiveSession = true;
        SubscribeToPuzzles();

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
        if (!isActiveSession || HasCompleted || completionRoutine != null || !isActiveAndEnabled) return;

        isActiveSession = false;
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

        if (waveSequenceToStart != null)
        {
            waveSequenceToStart.BeginSequence();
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