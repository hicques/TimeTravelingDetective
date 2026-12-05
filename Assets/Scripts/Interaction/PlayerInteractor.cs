using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerInteractor : MonoBehaviour
{
    public static bool IsReadingDocument { get; private set; }

    public Camera mainCamera;
    public SimpleFirstPersonController playerController;
    public float interactDistance = 3.2f;

    private IInteractable hoveredInteractable;
    private InteractableDocument openDoc;

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (playerController == null)
            playerController = GetComponent<SimpleFirstPersonController>();
    }

    void OnDisable()
    {
        IsReadingDocument = false;
        openDoc = null;
    }

    void Update()
    {
        if (GameInputGate.IsMenuBlockingWorld)
        {
            hoveredInteractable = null;
            return;
        }

        bool pressedInteract = PressedInteractKey();

        // If reading a document, press E or ESC to close
        if (openDoc != null)
        {
            if (pressedInteract || PressedEscapeKey())
                CloseDocument();
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked || mainCamera == null)
            return;

        // Raycast from center of screen, skipping the Player's own collider
        hoveredInteractable = null;
        Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, interactDistance, ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            IInteractable candidate = hit.collider.GetComponentInParent<IInteractable>();
            if (candidate is RevealableObject rev && rev.IsHiddenFromPlayer())
                candidate = null;

            hoveredInteractable = candidate;
            break; // Stop at the closest solid non-player object so walls still block interaction
        }

        if (hoveredInteractable != null && pressedInteract)
        {
            hoveredInteractable.Interact(this);
        }
    }

    public void TryOpenDocument(InteractableDocument doc)
    {
        if (doc.CanInteract())
        {
            openDoc = doc;
            IsReadingDocument = true;

            if (playerController != null)
                playerController.enabled = false;

            if (CaseManager.Instance != null && !string.IsNullOrEmpty(doc.evidenceId))
                CaseManager.Instance.CollectEvidence(doc.evidenceId);
        }
        else if (CaseManager.Instance != null)
        {
            CaseManager.Instance.QueueNotification(doc.lockedMessage);
        }
    }

    void CloseDocument()
    {
        openDoc = null;
        IsReadingDocument = false;

        if (playerController != null)
            playerController.enabled = true;
    }

    bool PressedInteractKey()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    bool PressedEscapeKey()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void OnGUI()
    {
        if (GameInputGate.IsMenuBlockingWorld)
            return;

        if (openDoc != null)
        {
            float w = 540f;
            float h = 380f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "");

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };

            GUI.Label(new Rect(x + 20, y + 18, w - 40, 32), openDoc.documentTitle, titleStyle);
            GUI.Label(new Rect(x + 25, y + 65, w - 50, h - 120), openDoc.fullText, bodyStyle);
            GUI.Label(new Rect(x + 20, y + h - 40, w - 40, 26), "[Press E or ESC to close]", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter });
        }
        else if (hoveredInteractable != null)
        {
            string prompt = $"[E] {hoveredInteractable.GetInteractPrompt()}";
            GUI.Box(new Rect(Screen.width * 0.5f - 170, Screen.height * 0.5f + 30, 340, 30), prompt);
        }
    }
}