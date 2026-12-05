using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class KeypadLock : MonoBehaviour, IInteractable
{
    public static bool IsKeypadOpen { get; private set; }

    [Header("Keypad Settings")]
    public string lockTitle = "2024 Safe";
    public string correctCode = "1984";
    public int maxDigits = 4;

    [Header("Persistence & GDD Flags")]
    [Tooltip("Flag saved in CaseManager once unlocked so it stays open across time jumps.")]
    public string unlockFlagToSet = "safe_2024_opened";
    [Tooltip("Optional: If this flag is already true (e.g., unlocked via Deduction Board), open automatically.")]
    public string externalUnlockFlag = "";

    [Header("What Changes When Unlocked")]
    public GameObject[] hideOnUnlock;
    public GameObject[] showOnUnlock;

    private bool isUnlocked = false;
    private bool isThisMenuOpen = false;
    private int openedFrame = -1;
    private string enteredCode = "";
    private string feedback = "";

    void Start()
    {
        if (CheckAlreadyUnlocked())
        {
            ApplyUnlockedVisuals();
        }
        else
        {
            ApplyLockedVisuals();
        }
    }

    void OnDisable()
    {
        if (isThisMenuOpen)
        {
            isThisMenuOpen = false;
            IsKeypadOpen = false;
        }
    }

    bool CheckAlreadyUnlocked()
    {
        if (CaseManager.Instance == null) return false;

        bool hasMain = !string.IsNullOrEmpty(unlockFlagToSet) && CaseManager.Instance.HasFlag(unlockFlagToSet);
        bool hasExternal = !string.IsNullOrEmpty(externalUnlockFlag) && CaseManager.Instance.HasFlag(externalUnlockFlag);
        return hasMain || hasExternal;
    }

    public string GetInteractPrompt()
    {
        return isUnlocked ? $"{lockTitle} (Already Open)" : $"Unlock {lockTitle}";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (isUnlocked) return;

        // If unlocked externally via Deduction Board (e.g. DED_E5 for 2004 Diary), open right away
        if (CheckAlreadyUnlocked())
        {
            UnlockNow();
            return;
        }

        OpenKeypad();
    }

    void OpenKeypad()
    {
        isThisMenuOpen = true;
        IsKeypadOpen = true;
        openedFrame = Time.frameCount;
        enteredCode = "";
        feedback = "Enter combination";

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseKeypad()
    {
        isThisMenuOpen = false;
        IsKeypadOpen = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (!isThisMenuOpen || Time.frameCount == openedFrame) return;

        bool pressedClose = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
            pressedClose = Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        pressedClose = Input.GetKeyDown(KeyCode.Escape);
#endif

        if (pressedClose)
            CloseKeypad();
    }

    void PressDigit(string digit)
    {
        if (enteredCode.Length >= maxDigits) return;
        enteredCode += digit;
        feedback = "";
    }

    void SubmitCode()
    {
        if (enteredCode == correctCode)
        {
            CloseKeypad();
            UnlockNow();
        }
        else
        {
            feedback = "WRONG CODE";
            enteredCode = "";
        }
    }

    void UnlockNow()
    {
        isUnlocked = true;

        if (CaseManager.Instance != null)
        {
            if (!string.IsNullOrEmpty(unlockFlagToSet))
                CaseManager.Instance.SetFlag(unlockFlagToSet);

            CaseManager.Instance.QueueNotification($"UNLOCKED: {lockTitle}");
        }

        ApplyUnlockedVisuals();
    }

    void ApplyLockedVisuals()
    {
        isUnlocked = false;
        if (hideOnUnlock != null)
        {
            foreach (GameObject obj in hideOnUnlock)
                if (obj != null) obj.SetActive(true);
        }
        if (showOnUnlock != null)
        {
            foreach (GameObject obj in showOnUnlock)
                if (obj != null) obj.SetActive(false);
        }
    }

    void ApplyUnlockedVisuals()
    {
        isUnlocked = true;
        if (hideOnUnlock != null)
        {
            foreach (GameObject obj in hideOnUnlock)
                if (obj != null) obj.SetActive(false);
        }
        if (showOnUnlock != null)
        {
            foreach (GameObject obj in showOnUnlock)
                if (obj != null) obj.SetActive(true);
        }
    }

    void OnGUI()
    {
        if (!isThisMenuOpen) return;

        float w = 300f;
        float h = 390f;
        float x = (Screen.width - w) * 0.5f;
        float y = (Screen.height - h) * 0.5f;

        GUI.Box(new Rect(x, y, w, h), "");

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        GUIStyle displayStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        GUI.Label(new Rect(x + 15, y + 14, w - 30, 28), lockTitle.ToUpper(), titleStyle);

        string display = enteredCode.PadRight(maxDigits, '-');
        GUI.Box(new Rect(x + 30, y + 48, w - 60, 44), display, displayStyle);

        GUI.Label(new Rect(x + 15, y + 96, w - 30, 22), feedback, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter });

        // 3x4 Keypad Grid
        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "OK" };
        float btnW = 72f;
        float btnH = 44f;
        float gap = 10f;
        float startX = x + (w - (btnW * 3 + gap * 2)) * 0.5f;
        float startY = y + 126f;

        for (int i = 0; i < keys.Length; i++)
        {
            int col = i % 3;
            int row = i / 3;
            Rect r = new Rect(startX + col * (btnW + gap), startY + row * (btnH + gap), btnW, btnH);

            if (GUI.Button(r, keys[i]))
            {
                if (keys[i] == "CLR")
                {
                    enteredCode = "";
                    feedback = "";
                }
                else if (keys[i] == "OK")
                {
                    SubmitCode();
                }
                else
                {
                    PressDigit(keys[i]);
                }
            }
        }

        if (GUI.Button(new Rect(x + 70, y + h - 42, w - 140, 30), "Cancel [ESC]"))
        {
            CloseKeypad();
        }
    }
}