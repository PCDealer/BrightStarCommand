using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CablePuzzleStandalone : MonoBehaviour
{
    [Header("Door & Unlock")]
    [SerializeField] private PanelDoorDrop panelDoor;
    [SerializeField] private bool startUnlockedImmediately = false;
    [SerializeField] private bool debugLogs = true;

    [Header("Abort / Close Target (Empty with UI Image Child)")]
    [SerializeField] private GameObject abortButtonObject;

    [Header("8 Left & 8 Right BoxCollider2D Connectors")]
    [SerializeField] private List<BoxCollider2D> leftConnectors = new List<BoxCollider2D>(8);
    [SerializeField] private List<BoxCollider2D> rightConnectors = new List<BoxCollider2D>(8);

    [Header("Optional Wire Settings")]
    [SerializeField] private RectTransform wireContainer; // Leave None to auto-create
    [SerializeField] private float wireThickness = 14f;

    [Header("8+ Colors (8 Picked & Shuffled Each Run)")]
    [SerializeField]
    private List<Color> colorPool = new List<Color>
    {
        Color.red,
        Color.blue,
        Color.yellow,
        Color.green,
        new Color(1f, 0.5f, 0f),
        new Color(0.75f, 0.2f, 1f),
        Color.cyan,
        new Color(1f, 0.35f, 0.65f),
        Color.white
    };

    [Header("Finish & Exit (0.5s Delay)")]
    [SerializeField] private float completeDelay = 0.5f;
    [SerializeField] private GameObject canvasToHide;

    public bool IsUnlocked { get; private set; }
    public bool IsCompleted { get; private set; }
    public event Action OnCompleted;

    private readonly Dictionary<BoxCollider2D, int> socketColorIds = new Dictionary<BoxCollider2D, int>();
    private readonly Dictionary<BoxCollider2D, Color> socketColors = new Dictionary<BoxCollider2D, Color>();
    private readonly HashSet<BoxCollider2D> usedSockets = new HashSet<BoxCollider2D>();
    private readonly Dictionary<BoxCollider2D, RectTransform> cables = new Dictionary<BoxCollider2D, RectTransform>();

    private BoxCollider2D draggedLeft;
    private RectTransform activeCable;
    private Coroutine completeRoutine;
    private int connectedCount;
    private bool pointerHeld;

    void OnEnable()
    {
        EnsureWireContainer();
        ResetPuzzle(startUnlockedImmediately);
        CheckDoorGoneAndUnlock();

        if (debugLogs)
        {
            Debug.Log($"[CablePuzzleStandalone] Enabled -> IsUnlocked={IsUnlocked}, DoorGone={IsDoorGone()}");
        }
    }

    void OnDisable()
    {
        if (completeRoutine != null)
        {
            StopCoroutine(completeRoutine);
            completeRoutine = null;
        }
        ClearCables();
    }

    private bool IsDoorGone()
    {
        if (panelDoor == null) return true;
        if (panelDoor.IsOpened) return true;
        if (!panelDoor.gameObject.activeInHierarchy) return true;

        for (int i = 0; i < panelDoor.transform.childCount; i++)
        {
            Transform child = panelDoor.transform.GetChild(i);
            if (child != null && !child.gameObject.activeInHierarchy)
            {
                return true;
            }
        }

        return false;
    }

    private void CheckDoorGoneAndUnlock()
    {
        if (IsCompleted || IsUnlocked) return;

        if (IsDoorGone())
        {
            IsUnlocked = true;
            if (debugLogs) Debug.Log("[CablePuzzleStandalone] PanelDoor (or child) is inactive/gone -> Puzzle UNLOCKED!");
        }
    }

    private void EnsureWireContainer()
    {
        if (wireContainer != null) return;

        GameObject holder = new GameObject("AutoWireContainer", typeof(RectTransform));
        holder.transform.SetParent(transform, false);
        wireContainer = holder.GetComponent<RectTransform>();
        wireContainer.anchorMin = Vector2.zero;
        wireContainer.anchorMax = Vector2.one;
        wireContainer.offsetMin = Vector2.zero;
        wireContainer.offsetMax = Vector2.zero;
    }

    public void ResetPuzzle(bool unlockNow)
    {
        if (completeRoutine != null)
        {
            StopCoroutine(completeRoutine);
            completeRoutine = null;
        }

        ClearCables();
        socketColorIds.Clear();
        socketColors.Clear();
        usedSockets.Clear();

        IsCompleted = false;
        IsUnlocked = unlockNow;
        draggedLeft = null;
        connectedCount = 0;
        pointerHeld = false;

        int pairs = Mathf.Min(8, leftConnectors.Count, rightConnectors.Count);
        if (pairs <= 0 || colorPool.Count == 0)
        {
            if (debugLogs) Debug.LogWarning("[CablePuzzleStandalone] Left/Right connectors or colorPool empty.");
            return;
        }

        List<int> poolIdx = new List<int>();
        for (int i = 0; i < colorPool.Count; i++) poolIdx.Add(i);
        Shuffle(poolIdx);

        List<int> chosen = new List<int>(pairs);
        for (int i = 0; i < pairs; i++) chosen.Add(poolIdx[i % poolIdx.Count]);

        List<int> leftShuffle = new List<int>(chosen);
        List<int> rightShuffle = new List<int>(chosen);
        Shuffle(leftShuffle);
        Shuffle(rightShuffle);

        for (int i = 0; i < pairs; i++)
        {
            SetSocketColor(leftConnectors[i], leftShuffle[i]);
            SetSocketColor(rightConnectors[i], rightShuffle[i]);
        }
    }

    /// <summary>
    /// Aborts the minigame: clears wires and progress, hides the canvas,
    /// and does NOT fire OnCompleted or completion events.
    /// </summary>
    public void AbortPuzzle()
    {
        if (completeRoutine != null)
        {
            StopCoroutine(completeRoutine);
            completeRoutine = null;
        }

        ClearCables();
        socketColorIds.Clear();
        socketColors.Clear();
        usedSockets.Clear();

        draggedLeft = null;
        connectedCount = 0;
        pointerHeld = false;
        IsUnlocked = false;
        IsCompleted = false;

        if (canvasToHide != null)
        {
            canvasToHide.SetActive(false);
        }

        if (debugLogs) Debug.Log("[CablePuzzleStandalone] Puzzle aborted via Abort Button Object (no completion events fired).");
    }

    private bool WasAbortTargetClicked(Vector2 screenPos)
    {
        if (abortButtonObject == null || !abortButtonObject.activeInHierarchy) return false;

        // Check the abort object itself and any child UI Image / RectTransform (like your X pic)
        RectTransform[] rects = abortButtonObject.GetComponentsInChildren<RectTransform>(false);
        for (int i = 0; i < rects.Length; i++)
        {
            RectTransform rt = rects[i];
            if (rt == null) continue;

            Camera uiCam = GetUiCamera(rt);
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, uiCam))
            {
                return true;
            }
        }

        // Fallback if it has a 2D collider
        Collider2D[] cols = abortButtonObject.GetComponentsInChildren<Collider2D>(false);
        if (cols.Length > 0)
        {
            Vector2 worldPt = ScreenToWorld2D(screenPos);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].OverlapPoint(worldPt))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void SetSocketColor(BoxCollider2D socket, int colorId)
    {
        if (socket == null) return;
        Color col = colorPool[colorId];
        socketColorIds[socket] = colorId;
        socketColors[socket] = col;

        Image img = socket.GetComponent<Image>();
        if (img != null) img.color = col;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    void Update()
    {
        if (IsCompleted) return;

        if (!IsUnlocked)
        {
            CheckDoorGoneAndUnlock();
        }

        if (!ReadPointer(out Vector2 screenPos, out bool isDown)) return;

        // Check for clicking the abort empty/child X image on mouse/touch press
        if (isDown && !pointerHeld && WasAbortTargetClicked(screenPos))
        {
            pointerHeld = true;
            AbortPuzzle();
            return;
        }

        if (!IsUnlocked)
        {
            pointerHeld = isDown;
            return;
        }

        if (isDown && !pointerHeld)
        {
            BeginCable(screenPos);
        }
        else if (isDown && pointerHeld && draggedLeft != null)
        {
            StretchCable(screenPos);
        }
        else if (!isDown && pointerHeld && draggedLeft != null)
        {
            ReleaseCable(screenPos);
        }

        pointerHeld = isDown;
    }

    private bool ReadPointer(out Vector2 screenPos, out bool isDown)
    {
        if (Mouse.current != null)
        {
            screenPos = Mouse.current.position.ReadValue();
            isDown = Mouse.current.leftButton.isPressed;
            return true;
        }
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
            isDown = true;
            return true;
        }
        screenPos = Vector2.zero;
        isDown = false;
        return false;
    }

    private Camera GetUiCamera(Component target)
    {
        Canvas canvas = target != null ? target.GetComponentInParent<Canvas>() : null;
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        if (canvas.worldCamera != null) return canvas.worldCamera;
        return Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
    }

    private Vector2 ScreenToWorld2D(Vector2 screenPos)
    {
        Camera cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (cam == null) return Vector2.zero;

        float z = Mathf.Abs(cam.transform.position.z - transform.position.z);
        if (z < 0.01f) z = Mathf.Abs(cam.transform.position.z);

        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, z));
        return new Vector2(w.x, w.y);
    }

    private Vector2 GetSocketScreenPoint(BoxCollider2D socket)
    {
        RectTransform rt = socket.GetComponent<RectTransform>();
        Camera uiCam = GetUiCamera(socket);

        if (rt != null)
        {
            return RectTransformUtility.WorldToScreenPoint(uiCam, rt.position);
        }

        Camera cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        return cam != null ? (Vector2)cam.WorldToScreenPoint(socket.transform.position) : Vector2.zero;
    }

    private bool IsSocketHit(BoxCollider2D socket, Vector2 screenPos, Vector2 worldPt)
    {
        if (socket == null) return false;

        RectTransform rt = socket.GetComponent<RectTransform>();
        if (rt != null)
        {
            Camera uiCam = GetUiCamera(socket);
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, uiCam))
            {
                return true;
            }
        }

        return socket.OverlapPoint(worldPt);
    }

    private void BeginCable(Vector2 screenPos)
    {
        Vector2 worldPt = ScreenToWorld2D(screenPos);
        foreach (BoxCollider2D left in leftConnectors)
        {
            if (left == null || usedSockets.Contains(left)) continue;
            if (IsSocketHit(left, screenPos, worldPt))
            {
                draggedLeft = left;
                Color col = socketColors.TryGetValue(left, out Color c) ? c : Color.white;
                activeCable = MakeCableStrip(col);
                Vector2 startScreen = GetSocketScreenPoint(left);
                AlignCableScreen(activeCable, startScreen, screenPos);
                if (debugLogs) Debug.Log($"[CablePuzzleStandalone] Dragging cable from {left.name}");
                break;
            }
        }
    }

    private void StretchCable(Vector2 screenPos)
    {
        if (draggedLeft == null || activeCable == null) return;
        Vector2 startScreen = GetSocketScreenPoint(draggedLeft);
        AlignCableScreen(activeCable, startScreen, screenPos);
    }

    private void ReleaseCable(Vector2 screenPos)
    {
        Vector2 worldPt = ScreenToWorld2D(screenPos);
        BoxCollider2D rightMatch = FindMatch(draggedLeft, screenPos, worldPt);

        if (rightMatch != null && activeCable != null)
        {
            usedSockets.Add(draggedLeft);
            usedSockets.Add(rightMatch);
            cables[draggedLeft] = activeCable;
            activeCable = null;

            Vector2 startScreen = GetSocketScreenPoint(draggedLeft);
            Vector2 endScreen = GetSocketScreenPoint(rightMatch);
            AlignCableScreen(cables[draggedLeft], startScreen, endScreen);
            connectedCount++;

            if (debugLogs) Debug.Log($"[CablePuzzleStandalone] Matched {draggedLeft.name} -> {rightMatch.name} ({connectedCount}/8)");

            int totalPairs = Mathf.Min(8, leftConnectors.Count, rightConnectors.Count);
            if (connectedCount >= totalPairs)
            {
                IsUnlocked = false;
                completeRoutine = StartCoroutine(CompleteSequence());
            }
        }
        else if (activeCable != null)
        {
            Destroy(activeCable.gameObject);
            activeCable = null;
        }

        draggedLeft = null;
    }

    private BoxCollider2D FindMatch(BoxCollider2D left, Vector2 screenPos, Vector2 worldPt)
    {
        if (left == null || !socketColorIds.TryGetValue(left, out int leftId)) return null;

        foreach (BoxCollider2D right in rightConnectors)
        {
            if (right == null || usedSockets.Contains(right)) continue;
            if (!IsSocketHit(right, screenPos, worldPt)) continue;
            if (socketColorIds.TryGetValue(right, out int rightId) && rightId == leftId)
            {
                return right;
            }
        }
        return null;
    }

    private IEnumerator CompleteSequence()
    {
        yield return new WaitForSeconds(completeDelay);

        if (canvasToHide != null)
        {
            canvasToHide.SetActive(false);
        }

        IsCompleted = true;
        OnCompleted?.Invoke();
        completeRoutine = null;
    }

    private RectTransform MakeCableStrip(Color color)
    {
        GameObject obj = new GameObject("CableStrip", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(wireContainer, false);

        Image img = obj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        return rt;
    }

    private void AlignCableScreen(RectTransform cable, Vector2 startScreen, Vector2 endScreen)
    {
        RectTransform parentRect = cable.parent as RectTransform;
        if (parentRect == null) return;

        Camera uiCam = GetUiCamera(parentRect);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, startScreen, uiCam, out Vector2 localStart);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, endScreen, uiCam, out Vector2 localEnd);

        Vector2 delta = localEnd - localStart;
        cable.anchoredPosition = localStart;
        cable.sizeDelta = new Vector2(delta.magnitude, wireThickness);
        cable.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    private void ClearCables()
    {
        if (activeCable != null)
        {
            Destroy(activeCable.gameObject);
            activeCable = null;
        }
        foreach (var kvp in cables)
        {
            if (kvp.Value != null) Destroy(kvp.Value.gameObject);
        }
        cables.Clear();
    }
}