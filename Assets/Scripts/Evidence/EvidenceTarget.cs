using UnityEngine;

public class EvidenceTarget : MonoBehaviour
{
    [Header("Evidence Identity (Matches GDD)")]
    public string evidenceId = "24_01";
    public string displayName = "Old Clock Scratches";

    [Header("Capture Rules")]
    [Tooltip("Maximum distance (in meters) the player can photograph this clue from.")]
    public float maxCaptureDistance = 5f;

    [HideInInspector]
    public bool isCaptured = false;
}