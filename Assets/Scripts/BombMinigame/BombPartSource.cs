using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class BombPartSource : MonoBehaviour
{
    [Header("Part Identity")]
    [SerializeField] private string partId = "bomb_part";

    [Header("Interaction")]
    [SerializeField] private float interactRange = 2f;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Color gizmoColor = Color.yellow;

    [Header("Optional Feedback")]
    [SerializeField] private UnityEvent onPartTaken;
    [SerializeField] private UnityEvent onAlreadyCarrying;

    private BombPartCarry playerCarry;

    private void Awake()
    {
        ResolveCarry();
    }

    private void Update()
    {
        ResolveCarry();
        if (playerTransform == null) return;

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (dist <= interactRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            TryGivePart();
        }
    }

    public void TryGivePart()
    {
        ResolveCarry();
        if (playerCarry == null) return;

        if (!playerCarry.TryPickUp(partId))
        {
            onAlreadyCarrying?.Invoke();
            return;
        }

        onPartTaken?.Invoke();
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
            if (playerCarry == null)
            {
                playerCarry = holder.gameObject.AddComponent<BombPartCarry>();
            }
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
            if (playerCarry == null)
            {
                playerCarry = playerTransform.gameObject.AddComponent<BombPartCarry>();
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}