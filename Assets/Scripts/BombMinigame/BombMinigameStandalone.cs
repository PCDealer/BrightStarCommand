using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class BombMinigameStandalone : MonoBehaviour
{
    [Serializable]
    public class KeypadButtonEntry
    {
        public string digit = "0";
        public Image uiImage;
        public BoxCollider2D buttonCollider;
    }

    [Header("Mixed 10-Char Code")]
    [SerializeField] private int totalCodeLength = 10;
    [SerializeField] private int requiredDigitCount = 4;
    [SerializeField] private bool randomizeCodeOnEnable = true;
    [SerializeField] private string symbolPool = "ABCDEFGHJKLMNPQRSTUVWXYZ@#$%&*";
    [SerializeField] private string targetCode = "1234";
    [SerializeField] private bool autoSubmitWhenFull = true;

    [Header("Keypad (Manual List)")]
    [SerializeField] private List<KeypadButtonEntry> keypadButtons = new List<KeypadButtonEntry>();

    [Header("Screens (TMP)")]
    [SerializeField] private TMP_Text enteredCodeText;
    [SerializeField] private TMP_Text mixedCodeReadoutText;

    [Header("Exit Timing")]
    [SerializeField] private float exitDelaySeconds = 2f;

    public event Action OnCompleted;

    private readonly List<char> enteredDigits = new List<char>();
    private string generatedMixedCode = "";
    private bool isHalted;
    private Coroutine exitRoutine;

    private void OnEnable()
    {
        isHalted = false;
        if (exitRoutine != null)
        {
            StopCoroutine(exitRoutine);
            exitRoutine = null;
        }

        enteredDigits.Clear();
        if (randomizeCodeOnEnable)
        {
            GenerateMixedCode();
        }
        else if (string.IsNullOrEmpty(generatedMixedCode))
        {
            generatedMixedCode = targetCode;
        }

        RefreshScreens();
    }

    private void Update()
    {
        if (isHalted) return;
        if (!PressedPrimaryClickThisFrame()) return;

        KeypadButtonEntry hitEntry = FindClickedKeypadEntry(GetPointerPosition());
        if (hitEntry != null)
        {
            PressDigit(hitEntry.digit);
        }
    }

    public void AbortMinigame()
    {
        if (exitRoutine != null)
        {
            StopCoroutine(exitRoutine);
            exitRoutine = null;
        }

        enteredDigits.Clear();
        isHalted = false;
        gameObject.SetActive(false);
    }

    public void PressDigit(string digit)
    {
        if (isHalted || string.IsNullOrEmpty(digit)) return;
        if (enteredDigits.Count >= requiredDigitCount) return;

        enteredDigits.Add(digit[0]);
        RefreshScreens();

        if (autoSubmitWhenFull && enteredDigits.Count == requiredDigitCount)
        {
            SubmitCode();
        }
    }

    public void Backspace()
    {
        if (isHalted || enteredDigits.Count == 0) return;
        enteredDigits.RemoveAt(enteredDigits.Count - 1);
        RefreshScreens();
    }

    public void ClearInput()
    {
        if (isHalted) return;
        enteredDigits.Clear();
        RefreshScreens();
    }

    public void SubmitCode()
    {
        if (isHalted) return;

        string attempt = new string(enteredDigits.ToArray());
        if (attempt == targetCode)
        {
            isHalted = true;
            exitRoutine = StartCoroutine(HaltAndExitRoutine());
        }
        else
        {
            enteredDigits.Clear();
            RefreshScreens();
        }
    }

    private IEnumerator HaltAndExitRoutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, exitDelaySeconds));
        exitRoutine = null;
        OnCompleted?.Invoke();
        gameObject.SetActive(false);
    }

    private KeypadButtonEntry FindClickedKeypadEntry(Vector2 screenPos)
    {
        if (EventSystem.current == null) return null;

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPos
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        for (int i = 0; i < results.Count; i++)
        {
            GameObject hitObj = results[i].gameObject;
            if (hitObj == null) continue;

            for (int j = 0; j < keypadButtons.Count; j++)
            {
                KeypadButtonEntry entry = keypadButtons[j];
                if (entry == null) continue;

                if (entry.uiImage != null && entry.uiImage.gameObject == hitObj)
                {
                    return entry;
                }

                if (entry.buttonCollider != null && entry.buttonCollider.gameObject == hitObj)
                {
                    return entry;
                }
            }
        }

        return null;
    }

    private void GenerateMixedCode()
    {
        int length = Mathf.Max(4, totalCodeLength);
        int digitCount = Mathf.Clamp(requiredDigitCount, 1, length);
        string pool = string.IsNullOrEmpty(symbolPool) ? "ABCDEFGHIJKLMNOPQRSTUVWXYZ" : symbolPool;

        List<bool> isDigitSlot = new List<bool>(length);
        for (int i = 0; i < length; i++)
        {
            isDigitSlot.Add(i < digitCount);
        }

        for (int i = isDigitSlot.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            bool temp = isDigitSlot[i];
            isDigitSlot[i] = isDigitSlot[j];
            isDigitSlot[j] = temp;
        }

        System.Text.StringBuilder mixedBuilder = new System.Text.StringBuilder(length);
        System.Text.StringBuilder digitsBuilder = new System.Text.StringBuilder(digitCount);

        for (int i = 0; i < length; i++)
        {
            if (isDigitSlot[i])
            {
                char d = (char)('0' + UnityEngine.Random.Range(0, 10));
                mixedBuilder.Append(d);
                digitsBuilder.Append(d);
            }
            else
            {
                char s = pool[UnityEngine.Random.Range(0, pool.Length)];
                mixedBuilder.Append(s);
            }
        }

        generatedMixedCode = mixedBuilder.ToString();
        targetCode = digitsBuilder.ToString();
    }

    private void RefreshScreens()
    {
        if (enteredCodeText != null)
        {
            System.Text.StringBuilder display = new System.Text.StringBuilder();
            for (int i = 0; i < requiredDigitCount; i++)
            {
                display.Append(i < enteredDigits.Count ? enteredDigits[i] : '_');
                if (i < requiredDigitCount - 1) display.Append(' ');
            }
            enteredCodeText.text = display.ToString();
        }

        if (mixedCodeReadoutText != null)
        {
            mixedCodeReadoutText.text = generatedMixedCode;
        }
    }

    private bool PressedPrimaryClickThisFrame()
    {
        if (Mouse.current != null)
        {
            return Mouse.current.leftButton.wasPressedThisFrame;
        }
        return Input.GetMouseButtonDown(0);
    }

    private Vector2 GetPointerPosition()
    {
        if (Mouse.current != null)
        {
            return Mouse.current.position.ReadValue();
        }
        return Input.mousePosition;
    }
}