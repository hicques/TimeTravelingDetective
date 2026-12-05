using UnityEngine;

public class InteractableDocument : MonoBehaviour, IInteractable
{
    [Header("Matches CaseData.json")]
    public string evidenceId = "24_06";

    [Header("Readable Content")]
    public string documentTitle = "Proxy Lease Agreement";
    [TextArea(5, 12)]
    public string fullText = "RESIDENTIAL LEASE AGREEMENT\n\nUnit: 4B\nTenant: [Signed via Proxy Agent]\nNote: Real identity withheld by agency.\nTerm: 2024.";

    [Header("Locked Message (if required flag not met yet)")]
    public string lockedMessage = "This is locked. You need more information first.";

    public string GetInteractPrompt()
    {
        return $"Read {documentTitle}";
    }

    public void Interact(PlayerInteractor interactor)
    {
        interactor.TryOpenDocument(this);
    }

    public bool CanInteract()
    {
        if (CaseManager.Instance == null) return true;
        EvidenceData data = CaseManager.Instance.GetEvidence(evidenceId);
        return data == null || CaseManager.Instance.AreFlagsMet(data.requires_flags);
    }
}