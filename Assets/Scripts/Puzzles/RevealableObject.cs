using UnityEngine;

public class RevealableObject : MonoBehaviour, IInteractable
{
    [Header("Interaction Prompt")]
    public string interactPrompt = "Lift Squeaking Floorboard";

    [Header("GDD Flag Gating")]
    [Tooltip("Leave empty if anyone can open it. Example: 'knows_bathroom_tile_location' or 'cabinet_2006_unlocked'.")]
    public string requiredFlag = "";
    [Tooltip("If true (like the 2006 bathroom tile), hides the [E] prompt until requiredFlag is met.")]
    public bool hideUntilFlagMet = false;
    public string lockedMessage = "It's locked.";

    [Header("State & Rewards On Open")]
    [Tooltip("Unique flag saved in CaseManager so this stays open when revisiting the era.")]
    public string openedStateFlag = "floorboard_2024_opened";
    [Tooltip("Optional GDD flag to set when opened (e.g. 'cabinet_2006_unlocked').")]
    public string flagToSetOnOpen = "";
    [Tooltip("Optional Evidence ID to auto-collect when opened (e.g. '06_08' Hidden Cabinet Key).")]
    public string collectEvidenceIdOnOpen = "";
    public string openNotification = "";

    [Header("What Changes When Opened")]
    public GameObject[] hideOnOpen;
    public GameObject[] showOnOpen;

    private bool isOpened = false;

    void Start()
    {
        bool alreadyOpen = CaseManager.Instance != null &&
                           !string.IsNullOrEmpty(openedStateFlag) &&
                           CaseManager.Instance.HasFlag(openedStateFlag);

        if (alreadyOpen)
            ApplyOpenVisuals();
        else
            ApplyClosedVisuals();
    }

    public bool IsHiddenFromPlayer()
    {
        if (isOpened) return true;
        if (!hideUntilFlagMet || string.IsNullOrEmpty(requiredFlag)) return false;
        return CaseManager.Instance == null || !CaseManager.Instance.HasFlag(requiredFlag);
    }

    public string GetInteractPrompt()
    {
        return interactPrompt;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (isOpened) return;

        bool flagMet = string.IsNullOrEmpty(requiredFlag) ||
                       (CaseManager.Instance != null && CaseManager.Instance.HasFlag(requiredFlag));

        if (!flagMet)
        {
            if (!hideUntilFlagMet)
                CaseManager.Instance?.QueueNotification(lockedMessage);
            return;
        }

        OpenNow();
    }

    void OpenNow()
    {
        isOpened = true;

        if (CaseManager.Instance != null)
        {
            if (!string.IsNullOrEmpty(openedStateFlag))
                CaseManager.Instance.SetFlag(openedStateFlag);

            if (!string.IsNullOrEmpty(flagToSetOnOpen))
                CaseManager.Instance.SetFlag(flagToSetOnOpen);

            if (!string.IsNullOrEmpty(collectEvidenceIdOnOpen))
                CaseManager.Instance.CollectEvidence(collectEvidenceIdOnOpen);

            if (!string.IsNullOrEmpty(openNotification))
                CaseManager.Instance.QueueNotification(openNotification);
        }

        ApplyOpenVisuals();
    }

    void ApplyClosedVisuals()
    {
        isOpened = false;
        if (hideOnOpen != null)
        {
            foreach (GameObject obj in hideOnOpen)
                if (obj != null) obj.SetActive(true);
        }
        if (showOnOpen != null)
        {
            foreach (GameObject obj in showOnOpen)
                if (obj != null) obj.SetActive(false);
        }
    }

    void ApplyOpenVisuals()
    {
        isOpened = true;
        if (hideOnOpen != null)
        {
            foreach (GameObject obj in hideOnOpen)
                if (obj != null) obj.SetActive(false);
        }
        if (showOnOpen != null)
        {
            foreach (GameObject obj in showOnOpen)
                if (obj != null) obj.SetActive(true);
        }
    }
}