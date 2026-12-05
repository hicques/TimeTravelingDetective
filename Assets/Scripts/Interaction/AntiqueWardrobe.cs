using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class AntiqueWardrobe : MonoBehaviour, IInteractable
{
    public static bool IsMenuOpen { get; private set; }

    private int openedFrame = -1;

    public string GetInteractPrompt()
    {
        return "Enter Antique Wardrobe (Time Travel)";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (EraManager.IsTransitioning) return;
        OpenMenu();
    }

    void OpenMenu()
    {
        IsMenuOpen = true;
        openedFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseMenu()
    {
        IsMenuOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (!IsMenuOpen || Time.frameCount == openedFrame) return;

        bool pressedClose = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
            pressedClose = Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame;
#else
        pressedClose = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E);
#endif

        if (pressedClose)
            CloseMenu();
    }

    void OnGUI()
    {
        if (!IsMenuOpen || CaseManager.Instance == null || EraManager.Instance == null) return;

        float w = 440f;
        float h = 340f;
        float x = (Screen.width - w) * 0.5f;
        float y = (Screen.height - h) * 0.5f;

        GUI.Box(new Rect(x, y, w, h), "");

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        GUI.Label(new Rect(x + 20, y + 18, w - 40, 32), "THE ANTIQUE WARDROBE", titleStyle);
        GUI.Label(new Rect(x + 20, y + 48, w - 40, 24), "Choose an unlocked era to step into:", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter });

        float btnY = y + 86f;
        float btnH = 42f;
        float gap = 10f;

        foreach (EraData era in CaseManager.Instance.Database.eras)
        {
            bool isCurrent = EraManager.Instance.CurrentEraId == era.id;
            bool isUnlocked = CaseManager.Instance.HasFlag(era.unlock_flag);

            GUI.enabled = isUnlocked && !isCurrent;

            string buttonText;
            if (isCurrent)
                buttonText = $"[CURRENT ERA]  {era.year} — {era.name}";
            else if (isUnlocked)
                buttonText = $"Jump to {era.year} — {era.name}";
            else
                buttonText = $"[LOCKED]  {era.year} — Deduce clue on Corkboard";

            if (GUI.Button(new Rect(x + 30f, btnY, w - 60f, btnH), buttonText))
            {
                CloseMenu();
                EraManager.Instance.TravelToEra(era.id);
            }

            btnY += btnH + gap;
        }

        GUI.enabled = true;

        if (GUI.Button(new Rect(x + 120f, y + h - 46f, w - 240f, 32f), "Step Back Out [ESC]"))
        {
            CloseMenu();
        }
    }
}