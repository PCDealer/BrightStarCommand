using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class BombDoorAssembly : MonoBehaviour
{
    [Header("Part Requirements")]
    [SerializeField] private string requiredPartId = "bomb_part";
    [Min(1)][SerializeField] private int requiredParts = 4;

    [Header("Interaction")]
    [SerializeField] private float interactRange = 2f;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Color gizmoColor = Color.red;

    [Header("First-Part Visuals (Enabled Once on Part 1)")]
    [Tooltip("Empty parent containing the door-close and bomb children. Starts inactive.")]
    [SerializeField] private GameObject doorAndBombVisualsRoot;
    [SerializeField] private List<GameObject> extraFirstPartEnable = new List<GameObject>();

    [Header("Unlock -> Minigame Trigger")]
    [Tooltip("Disabled in scene; enabled once all requiredParts are attached.")]
    [SerializeField] private OverworldMinigameTrigger minigameTrigger;
    [SerializeField] private bool disableAssemblyAfterUnlock = true;

    [Header("Optional Events")]
    [SerializeField] private UnityEvent onPartAttached;
    [SerializeField] private UnityEvent onPartsCompleted;

    public int AttachedCount { get; private set; }
    public bool IsReadyForMinigame { get; private set; }

    private BombPartCarry playerCarry;

    private void Awake()
    {
        ResolveCarry();

        if (minigameTrigger != null)
        {
            minigameTrigger.enabled = false;
        }
    }

    private void Update()
    {
        if (IsReadyForMinigame) return;

        ResolveCarry();
        if (playerTransform == null) return;

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (dist <= interactRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            TryAttachPart();
        }
    }

    public void TryAttachPart()
    {
        if (IsReadyForMinigame) return;

        ResolveCarry();
        if (playerCarry == null || !playerCarry.Matches(requiredPartId)) return;

        playerCarry.Consume();
        AttachedCount++;

        if (AttachedCount == 1)
        {
            EnableFirstPartVisuals();
        }

        onPartAttached?.Invoke();

        if (AttachedCount >= requiredParts)
        {
            IsReadyForMinigame = true;
            onPartsCompleted?.Invoke();

            if (minigameTrigger != null)
            {
                minigameTrigger.gameObject.SetActive(true);
                minigameTrigger.enabled = true;
            }

            if (disableAssemblyAfterUnlock)
            {
                enabled = false;
            }
        }
    }

    private void EnableFirstPartVisuals()
    {
        if (doorAndBombVisualsRoot != null)
        {
            doorAndBombVisualsRoot.SetActive(true);
        }

        for (int i = 0; i < extraFirstPartEnable.Count; i++)
        {
            GameObject go = extraFirstPartEnable[i];
            if (go != null) go.SetActive(true);
        }
    }

    private void ResolveCarry()
    {
        if (playerCarry != null)
        {
            if (playerTransform == null) playerTransform = playerCarry.transform;
            return;
        }

        PlayerHolder holder = FindAnyObjectByType<PlayerHolder>();
        if (holder != null)
        {
            playerTransform = holder.transform;
            playerCarry = holder.GetComponent<BombPartCarry>();
            return;
        }

        if (playerTransform == null && !string.IsNullOrEmpty(playerTag))
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        if (playerTransform != null)
        {
            playerCarry = playerTransform.GetComponent<BombPartCarry>();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}