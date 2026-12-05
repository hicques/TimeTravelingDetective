using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EndgameMemoirUI : MonoBehaviour
{
    public static EndgameMemoirUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("Testing Helper (Uncheck before final release!)")]
    [Tooltip("Press F9 in Play Mode to unlock all endgame deductions & test the PI's Memoir immediately.")]
    public bool enableDebugF9Shortcut = true;

    private class MemoirEntry
    {
        public string title;
        public string quote;
        public string expectedDeductionId;
        public bool isVerified;
    }

    private List<MemoirEntry> entries = new();
    private int selectedEntryIndex = 0;
    private Vector2 deductionScrollPos = Vector2.zero;
    private string feedback = "Select a Memoir Entry on the left, then click the matching Deduction on the right.";
    private Color feedbackColor = Color.white;
    private bool showEpilogue = false;

    void Awake()
    {
        Instance = this;
        BuildMemoirEntries();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        IsOpen = false;
    }

    void BuildMemoirEntries()
    {
        entries = new List<MemoirEntry>
        {
            new MemoirEntry
            {
                title = "1. The Mechanism",
                quote = "\"The rumors weren't ghosts or the writer's drugs—the antique wardrobe moves you through time.\"",
                expectedDeductionId = "DED_F6"
            },
            new MemoirEntry
            {
                title = "2. The 2006 \"Intruder\"",
                quote = "\"The bloody knife and clock scratches belong to the 2004 tenant who jumped ahead by accident.\"",
                expectedDeductionId = "DED_F4"
            },
            new MemoirEntry
            {
                title = "3. The Missing Paintings",
                quote = "\"The famous artist's canvases started in this flat in 2004—and ended up downstairs.\"",
                expectedDeductionId = "DED_F1"
            },
            new MemoirEntry
            {
                title = "4A. Unfinished Thread — The Missing Tenant",
                quote = "[Final page ends abruptly] Who was the 2024 proxy tenant who never came home?",
                expectedDeductionId = "DED_D7"
            },
            new MemoirEntry
            {
                title = "4B. Unfinished Thread — The Siblings' Letter",
                quote = "[Found in the PI's coat] Who were the siblings actually trying to hire him to find?",
                expectedDeductionId = "DED_F3"
            },
            new MemoirEntry
            {
                title = "4C. Unfinished Thread — The ICU Fire Hero",
                quote = "[Basement fire report] Who is the unidentified homeless hero with the old jagged hand scar?",
                expectedDeductionId = "DED_F7"
            }
        };
    }

    void Update()
    {
        if (enableDebugF9Shortcut && PressedF9())
        {
            CaseManager.Instance?.DebugUnlockEndgameForTesting();
        }

        if (!IsOpen) return;

        if (PressedEscape())
            CloseMemoir();
    }

    public void OpenMemoir()
    {
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // If already solved in a saved game, restore verified marks
        if (CaseManager.Instance != null && CaseManager.Instance.HasFlag("case_solved"))
        {
            foreach (MemoirEntry e in entries) e.isVerified = true;
            showEpilogue = true;
        }
        else
        {
            showEpilogue = false;
            SelectNextUnverified();
        }
    }

    public void CloseMemoir()
    {
        IsOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void TryMatchDeduction(string deductionId)
    {
        if (selectedEntryIndex < 0 || selectedEntryIndex >= entries.Count) return;

        MemoirEntry current = entries[selectedEntryIndex];
        if (current.isVerified) return;

        if (deductionId == current.expectedDeductionId)
        {
            current.isVerified = true;
            feedback = $"VERIFIED: {current.title} confirmed!";
            feedbackColor = new Color(0.55f, 1f, 0.55f, 1f);

            if (AllEntriesVerified())
            {
                CaseManager.Instance?.SetFlag("case_solved");
                showEpilogue = true;
            }
            else
            {
                SelectNextUnverified();
            }
        }
        else
        {
            feedback = "That deduction doesn't quite answer this entry. Check the wording and try another.";
            feedbackColor = new Color(1f, 0.55f, 0.55f, 1f);
        }
    }

    bool AllEntriesVerified()
    {
        foreach (MemoirEntry e in entries)
        {
            if (!e.isVerified) return false;
        }
        return true;
    }

    void SelectNextUnverified()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (!entries[i].isVerified)
            {
                selectedEntryIndex = i;
                return;
            }
        }
    }

    void ResetCaseAndRestart()
    {
        IsOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (CaseManager.Instance != null)
        {
            CaseManager.Instance.DeleteSaveData();
            Destroy(CaseManager.Instance.gameObject);
        }

        SceneManager.LoadScene(0);
    }

    bool PressedEscape()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    bool PressedF9()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F9);
#endif
    }

    void OnGUI()
    {
        if (!IsOpen || CaseManager.Instance == null) return;

        if (showEpilogue)
        {
            DrawEpilogueScreen();
            return;
        }

        DrawVerificationBoard();
    }

    void DrawVerificationBoard()
    {
        float margin = 40f;
        float w = Screen.width - margin * 2f;
        float h = Screen.height - margin * 2f;

        GUI.Box(new Rect(margin, margin, w, h), "");

        GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        GUI.Label(new Rect(margin + 24f, margin + 16f, w - 200f, 34f), "PI'S RECOVERED CASE MEMOIR (INV_04) — FINAL VERIFICATION", headerStyle);

        if (GUI.Button(new Rect(margin + w - 150f, margin + 16f, 126f, 32f), "Close [ESC]"))
        {
            CloseMemoir();
            return;
        }

        // Left Column: 6 Memoir Entries
        float leftX = margin + 24f;
        float topY = margin + 66f;
        float colGap = 24f;
        float leftW = (w - 48f - colGap) * 0.54f;
        float rightX = leftX + leftW + colGap;
        float rightW = (w - 48f - colGap) * 0.46f;
        float bodyH = h - 135f;

        float entryH = (bodyH - 50f) / entries.Count;

        for (int i = 0; i < entries.Count; i++)
        {
            MemoirEntry entry = entries[i];
            Rect r = new Rect(leftX, topY + i * (entryH + 8f), leftW, entryH);

            Color prevColor = GUI.backgroundColor;
            if (entry.isVerified)
                GUI.backgroundColor = new Color(0.35f, 0.85f, 0.45f, 1f);
            else if (i == selectedEntryIndex)
                GUI.backgroundColor = new Color(1f, 0.82f, 0.35f, 1f);

            string status = entry.isVerified ? "[VERIFIED]" : (i == selectedEntryIndex ? "[SELECTED]" : "[PENDING]");
            string label = $"{status}  {entry.title}\n{entry.quote}";

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true,
                fontSize = 13,
                padding = new RectOffset(12, 12, 6, 6)
            };

            if (GUI.Button(r, label, btnStyle) && !entry.isVerified)
            {
                selectedEntryIndex = i;
            }

            GUI.backgroundColor = prevColor;
        }

        // Right Column: Player's Unlocked Deductions (Scrollable)
        GUI.Label(new Rect(rightX, topY - 24f, rightW, 24f), "YOUR UNLOCKED DEDUCTIONS (Click to match selected entry):");

        List<string> dedIds = new List<string>(CaseManager.Instance.GetUnlockedDeductionIds());
        float itemH = 62f;
        float contentH = Mathf.Max(bodyH, dedIds.Count * (itemH + 8f) + 10f);

        Rect scrollViewRect = new Rect(rightX, topY, rightW, bodyH);
        Rect scrollContentRect = new Rect(0f, 0f, rightW - 22f, contentH);

        deductionScrollPos = GUI.BeginScrollView(scrollViewRect, deductionScrollPos, scrollContentRect);

        GUIStyle dedStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true,
            fontSize = 13,
            padding = new RectOffset(10, 10, 6, 6)
        };

        for (int i = 0; i < dedIds.Count; i++)
        {
            DeductionData ded = CaseManager.Instance.GetDeduction(dedIds[i]);
            if (ded == null) continue;

            Rect itemRect = new Rect(0f, i * (itemH + 8f), rightW - 24f, itemH);
            if (GUI.Button(itemRect, $"[{ded.id}]  {ded.conclusion}", dedStyle))
            {
                TryMatchDeduction(ded.id);
            }
        }

        GUI.EndScrollView();

        // Bottom Feedback Bar
        GUIStyle fbStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(14, 14, 6, 6)
        };
        Color prevContent = GUI.contentColor;
        GUI.contentColor = feedbackColor;
        GUI.Box(new Rect(margin + 24f, margin + h - 52f, w - 48f, 36f), feedback, fbStyle);
        GUI.contentColor = prevContent;
    }

    void DrawEpilogueScreen()
    {
        float w = 680f;
        float h = 420f;
        float x = (Screen.width - w) * 0.5f;
        float y = (Screen.height - h) * 0.5f;

        GUI.Box(new Rect(x, y, w, h), "");

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 26,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft
        };

        GUI.Label(new Rect(x + 20f, y + 24f, w - 40f, 38f), "CASE CLOSED — ALL 4 ERAS RESOLVED", titleStyle);

        string epilogue =
            "You completed the investigation the PI died before finishing:\n\n" +
            "• The Antique Wardrobe was never a ghost or a hallucination—it linked 2004, 2006, 2016, and 2024.\n\n" +
            "• The missing 2024 proxy tenant was the unidentified victim from your last unsolved street-violence case, hired to trace the vanished artist's canvases.\n\n" +
            "• The unidentified hero recovering in the ICU from the basement fire is the 2004 art student—now finally identified and reunited with their siblings.";

        GUI.Label(new Rect(x + 36f, y + 84f, w - 72f, 240f), epilogue, bodyStyle);

        if (GUI.Button(new Rect(x + 90f, y + h - 64f, 220f, 40f), "Keep Exploring Apartment"))
        {
            CloseMemoir();
        }

        if (GUI.Button(new Rect(x + w - 310f, y + h - 64f, 220f, 40f), "New Game (Reset Save)"))
        {
            ResetCaseAndRestart();
        }
    }
}