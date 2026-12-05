using System;
using System.IO;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PhotoCameraController : MonoBehaviour
{
    [Header("Camera References")]
    public Camera mainCamera;
    public Camera captureCamera;

    [Header("Detection Settings")]
    public LayerMask evidenceLayer;
    public LayerMask obstacleLayer;
    public float maxScanDistance = 6f;
    [Tooltip("Small forgiving sphere radius so thin clues are easier to aim at.")]
    public float aimAssistRadius = 0.12f;

    [Header("Zoom Settings (Scroll Wheel while aiming)")]
    public float normalFOV = 60f;
    public float defaultAimFOV = 42f;
    public float minZoomFOV = 22f;
    public float maxZoomFOV = 52f;
    public float zoomStep = 4f;
    public float zoomSpeed = 12f;

    [Header("Saved Photo Settings")]
    public int photoWidth = 1280;
    public int photoHeight = 720;
    [Range(50, 100)] public int jpgQuality = 85;

    [Header("Audio (Optional custom clip; auto-generates click if empty)")]
    public AudioClip customShutterClip;

    private bool isAiming = false;
    private bool isCapturing = false;
    private float currentAimFOV;
    private EvidenceTarget currentTarget = null;

    private float flashAlpha = 0f;
    private Texture2D whiteTexture;
    private AudioSource audioSource;
    private AudioClip shutterClip;

    private string SaveFolderPath => Path.Combine(Application.persistentDataPath, "SavedPhotos");

    void Start()
    {
        currentAimFOV = defaultAimFOV;

        if (!Directory.Exists(SaveFolderPath))
            Directory.CreateDirectory(SaveFolderPath);

        if (captureCamera != null)
            captureCamera.enabled = false;

        whiteTexture = new Texture2D(1, 1);
        whiteTexture.SetPixel(0, 0, Color.white);
        whiteTexture.Apply();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        shutterClip = customShutterClip != null ? customShutterClip : GenerateShutterClickClip();
    }

    void OnDestroy()
    {
        if (whiteTexture != null)
            Destroy(whiteTexture);
    }

    void Update()
    {
        if (flashAlpha > 0f)
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 4.5f);

        if (Cursor.lockState != CursorLockMode.Locked || GameInputGate.IsGameplayBlocked)
        {
            isAiming = false;
            currentTarget = null;
            return;
        }

        ReadInputs(out bool holdingAim, out bool pressedShutter, out float scrollDelta);

        if (holdingAim && !isAiming)
            currentAimFOV = defaultAimFOV;

        isAiming = holdingAim;

        if (isAiming && Mathf.Abs(scrollDelta) > 0.01f)
        {
            currentAimFOV = Mathf.Clamp(currentAimFOV - Mathf.Sign(scrollDelta) * zoomStep, minZoomFOV, maxZoomFOV);
        }

        float targetFOV = isAiming ? currentAimFOV : normalFOV;
        mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, targetFOV, Time.deltaTime * zoomSpeed);

        if (isAiming)
        {
            currentTarget = DetectSingleEvidence();

            if (pressedShutter && !isCapturing)
                CapturePhotoAsync(currentTarget);
        }
        else
        {
            currentTarget = null;
        }
    }

    void ReadInputs(out bool holdingAim, out bool pressedShutter, out float scrollDelta)
    {
#if ENABLE_INPUT_SYSTEM
        holdingAim = Mouse.current != null && Mouse.current.rightButton.isPressed;
        pressedShutter = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        scrollDelta = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
        holdingAim = Input.GetMouseButton(1);
        pressedShutter = Input.GetMouseButtonDown(0);
        scrollDelta = Input.mouseScrollDelta.y;
#endif
    }

    bool IsTargetAvailable(EvidenceTarget target)
    {
        if (target == null) return false;
        if (CaseManager.Instance == null) return true;

        EvidenceData data = CaseManager.Instance.GetEvidence(target.evidenceId);
        return data == null || CaseManager.Instance.AreFlagsMet(data.requires_flags);
    }

    EvidenceTarget DetectSingleEvidence()
    {
        Ray centerRay = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        // 1. Direct center raycast against walls AND evidence (closest hit wins)
        if (Physics.Raycast(centerRay, out RaycastHit directHit, maxScanDistance, evidenceLayer | obstacleLayer))
        {
            EvidenceTarget target = directHit.collider.GetComponentInParent<EvidenceTarget>();

            // If the closest hit is a wall or furniture, stop immediately
            if (target == null)
                return null;

            if (directHit.distance <= target.maxCaptureDistance && IsTargetAvailable(target))
                return target;

            return null;
        }

        // 2. Forgiving SphereCast only runs if the center ray hit empty space (not a wall)
        if (Physics.SphereCast(centerRay, aimAssistRadius, out RaycastHit assistHit, maxScanDistance, evidenceLayer))
        {
            EvidenceTarget target = assistHit.collider.GetComponentInParent<EvidenceTarget>();
            if (target != null && assistHit.distance <= target.maxCaptureDistance && IsTargetAvailable(target))
            {
                bool blockedByWall = Physics.Linecast(centerRay.origin, assistHit.point, obstacleLayer);
                if (!blockedByWall)
                    return target;
            }
        }

        return null;
    }

    async void CapturePhotoAsync(EvidenceTarget target)
    {
        if (target == null)
        {
            CaseManager.Instance?.QueueNotification("No evidence in frame.");
            return;
        }

        isCapturing = true;

        try
        {
            // Trigger tactile flash + shutter sound
            flashAlpha = 0.85f;
            if (audioSource != null && shutterClip != null)
                audioSource.PlayOneShot(shutterClip, 0.7f);

            captureCamera.fieldOfView = mainCamera.fieldOfView;

            RenderTexture rt = new RenderTexture(photoWidth, photoHeight, 24);
            captureCamera.targetTexture = rt;
            captureCamera.Render();

            RenderTexture.active = rt;
            Texture2D photo = new Texture2D(photoWidth, photoHeight, TextureFormat.RGB24, false);
            photo.ReadPixels(new Rect(0, 0, photoWidth, photoHeight), 0, 0);
            photo.Apply();

            captureCamera.targetTexture = null;
            RenderTexture.active = null;
            Destroy(rt);

            target.isCaptured = true;

            if (CaseManager.Instance != null)
                CaseManager.Instance.CollectEvidence(target.evidenceId, photo);

            byte[] jpgBytes = photo.EncodeToJPG(jpgQuality);
            string filePath = Path.Combine(SaveFolderPath, $"{target.evidenceId}.jpg");
            await File.WriteAllBytesAsync(filePath, jpgBytes);

            Debug.Log($"[PhotoCamera] Saved evidence photo to: {filePath}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[PhotoCamera] Failed to save photo: {ex.Message}");
        }
        finally
        {
            isCapturing = false;
        }
    }

    // Generates a crisp 55ms mechanical camera click so audio works with zero assets
    AudioClip GenerateShutterClickClip()
    {
        int sampleRate = 44100;
        int samples = (int)(sampleRate * 0.055f);
        float[] data = new float[samples];
        System.Random rng = new System.Random(42);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            // Two short mechanical snaps (mirror up + shutter close)
            float env1 = Mathf.Exp(-t * 45f);
            float env2 = t > 0.35f ? Mathf.Exp(-(t - 0.35f) * 55f) * 0.75f : 0f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            data[i] = noise * (env1 + env2) * 0.6f;
        }

        AudioClip clip = AudioClip.Create("ProceduralShutterClick", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void OnGUI()
    {
        if (flashAlpha > 0.01f && whiteTexture != null)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, flashAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), whiteTexture);
            GUI.color = prev;
        }

        if (GameInputGate.IsGameplayBlocked) return;

        if (isAiming)
        {
            float boxSize = 140f;
            float x = (Screen.width - boxSize) * 0.5f;
            float y = (Screen.height - boxSize) * 0.5f;

            GUI.color = currentTarget != null ? Color.green : Color.white;
            GUI.Box(new Rect(x, y, boxSize, boxSize), "");

            float zoomMult = normalFOV / mainCamera.fieldOfView;
            string label = currentTarget != null
                ? $"[LOCKED] {currentTarget.displayName}\nLeft-Click: Snap  |  Scroll: Zoom ({zoomMult:F1}x)"
                : $"Aim at a clue...  |  Scroll: Zoom ({zoomMult:F1}x)";

            GUIStyle labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
            GUI.Label(new Rect(Screen.width * 0.5f - 180f, y + boxSize + 10f, 360f, 44f), label, labelStyle);
            GUI.color = Color.white;
        }
        else
        {
            GUI.Box(new Rect(Screen.width * 0.5f - 2f, Screen.height * 0.5f - 2f, 4f, 4f), "");
        }
    }
}