using UnityEngine;
using UnityEngine.InputSystem;

public class MinigamePlayerLock : MonoBehaviour
{
    [Header("Minigame Canvas to Watch")]
    [SerializeField] private GameObject minigameCanvas;

    [Header("Player References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private Rigidbody2D playerRb;

    private bool wasLocked;

    void Awake()
    {
        if (playerController == null)
            playerController = FindAnyObjectByType<PlayerController>();

        if (playerInput == null && playerController != null)
            playerInput = playerController.GetComponent<PlayerInput>();

        if (playerRb == null && playerController != null)
            playerRb = playerController.GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        if (minigameCanvas == null)
            minigameCanvas = gameObject;

        ApplyLock(force: true);
    }

    void OnDisable()
    {
        SetLocked(false);
        wasLocked = false;
    }

    void Update()
    {
        ApplyLock(force: false);
    }

    private void ApplyLock(bool force)
    {
        bool shouldLock = minigameCanvas != null && minigameCanvas.activeInHierarchy;
        if (!force && shouldLock == wasLocked) return;

        wasLocked = shouldLock;
        SetLocked(shouldLock);
    }

    private void SetLocked(bool locked)
    {
        if (playerController != null)
        {
            playerController.SetMinigameLocked(locked);
            playerController.enabled = !locked;
        }

        if (playerInput != null)
        {
            playerInput.enabled = !locked;
        }

        if (locked && playerRb != null)
        {
            playerRb.linearVelocity = Vector2.zero;
        }
    }
}