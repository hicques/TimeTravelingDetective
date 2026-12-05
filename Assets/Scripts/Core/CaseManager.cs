using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class CaseManager : MonoBehaviour
{
    public static CaseManager Instance { get; private set; }

    public CaseDatabase Database { get; private set; }
    public string SavedEraId { get; set; } = "ERA_2024";

    private Dictionary<string, EvidenceData> evidenceLookup = new();
    private Dictionary<string, DeductionData> deductionLookup = new();

    private HashSet<string> activeFlags = new();
    private HashSet<string> collectedEvidenceIds = new();
    private HashSet<string> unlockedDeductionIds = new();
    private Dictionary<string, Texture2D> evidencePhotos = new();

    public event Action<EvidenceData> OnEvidenceCollected;
    public event Action<DeductionData> OnDeductionUnlocked;
    public event Action<string> OnFlagSet;

    private readonly Queue<string> notificationQueue = new();
    private string currentNotification = "";
    private float notificationTimer = 0f;
    private bool isLoadingSave = false;

    private string SaveFolder => Path.Combine(Application.persistentDataPath, "Saves");
    private string SaveFilePath => Path.Combine(SaveFolder, "save_slot_0.json");
    private string PhotoFolder => Path.Combine(Application.persistentDataPath, "SavedPhotos");

    [Serializable]
    private class SaveData
    {
        public string currentEraId = "ERA_2024";
        public List<string> activeFlags = new();
        public List<string> collectedEvidenceIds = new();
        public List<string> unlockedDeductionIds = new();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadDatabase();
        LoadProgress();
    }

    void LoadDatabase()
    {
        TextAsset jsonFile = Resources.Load<TextAsset>("CaseData");
        if (jsonFile == null)
        {
            Debug.LogError("[CaseManager] Could not find Assets/Resources/CaseData.json!");
            return;
        }

        Database = JsonUtility.FromJson<CaseDatabase>(jsonFile.text);

        foreach (string flag in Database.initialTrueFlags)
            activeFlags.Add(flag);

        foreach (EvidenceData item in Database.evidence)
            evidenceLookup[item.id] = item;

        foreach (DeductionData ded in Database.deductions)
            deductionLookup[ded.id] = ded;

        foreach (EvidenceData item in Database.evidence)
        {
            if (item.era == "STARTING_INVENTORY" && AreFlagsMet(item.requires_flags))
                collectedEvidenceIds.Add(item.id);
        }

        Debug.Log($"[CaseManager] Loaded {evidenceLookup.Count} evidence items and {deductionLookup.Count} deductions.");
    }

    void LoadProgress()
    {
        if (!File.Exists(SaveFilePath)) return;

        isLoadingSave = true;
        try
        {
            string json = File.ReadAllText(SaveFilePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null) return;

            if (!string.IsNullOrEmpty(data.currentEraId))
                SavedEraId = data.currentEraId;

            foreach (string flag in data.activeFlags)
                activeFlags.Add(flag);

            foreach (string evId in data.collectedEvidenceIds)
                collectedEvidenceIds.Add(evId);

            foreach (string dedId in data.unlockedDeductionIds)
                unlockedDeductionIds.Add(dedId);

            LoadSavedPhotosFromDisk();
            Debug.Log($"[CaseManager] Save loaded! Era: {SavedEraId}, Evidence: {collectedEvidenceIds.Count}, Deductions: {unlockedDeductionIds.Count}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CaseManager] Failed to load save: {ex.Message}");
        }
        finally
        {
            isLoadingSave = false;
        }
    }

    void LoadSavedPhotosFromDisk()
    {
        if (!Directory.Exists(PhotoFolder)) return;

        foreach (string evId in collectedEvidenceIds)
        {
            string photoPath = Path.Combine(PhotoFolder, $"{evId}.jpg");
            if (!File.Exists(photoPath)) continue;

            byte[] bytes = File.ReadAllBytes(photoPath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (ImageConversion.LoadImage(tex, bytes))
            {
                evidencePhotos[evId] = tex;
            }
            else
            {
                Destroy(tex);
            }
        }
    }

    public void SaveProgress()
    {
        if (isLoadingSave) return;

        try
        {
            if (!Directory.Exists(SaveFolder))
                Directory.CreateDirectory(SaveFolder);

            SaveData data = new SaveData
            {
                currentEraId = SavedEraId,
                activeFlags = new List<string>(activeFlags),
                collectedEvidenceIds = new List<string>(collectedEvidenceIds),
                unlockedDeductionIds = new List<string>(unlockedDeductionIds)
            };

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SaveFilePath, json);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CaseManager] Failed to save progress: {ex.Message}");
        }
    }

    [ContextMenu("Delete Save File")]
    public void DeleteSaveData()
    {
        if (File.Exists(SaveFilePath))
            File.Delete(SaveFilePath);

        if (Directory.Exists(PhotoFolder))
        {
            foreach (string file in Directory.GetFiles(PhotoFolder, "*.jpg"))
                File.Delete(file);
        }

        Debug.Log("[CaseManager] Save file and saved photos cleared.");
    }

    void Update()
    {
        if (notificationTimer > 0f)
        {
            notificationTimer -= Time.deltaTime;
            if (notificationTimer <= 0f)
                currentNotification = "";
        }

        if (string.IsNullOrEmpty(currentNotification) && notificationQueue.Count > 0)
        {
            currentNotification = notificationQueue.Dequeue();
            notificationTimer = 3.5f;
        }
    }

    public EvidenceData GetEvidence(string id)
    {
        evidenceLookup.TryGetValue(id, out EvidenceData data);
        return data;
    }

    public DeductionData GetDeduction(string id)
    {
        deductionLookup.TryGetValue(id, out DeductionData data);
        return data;
    }

    public bool HasFlag(string flag) => activeFlags.Contains(flag);

    public bool CanOpenEndgameMemoir()
    {
        return HasFlag("pi_memoir_unlocked") && HasFlag("diary_2004_unlocked");
    }

    public bool AreFlagsMet(List<string> requiredFlags)
    {
        if (requiredFlags == null || requiredFlags.Count == 0) return true;
        foreach (string flag in requiredFlags)
        {
            if (!activeFlags.Contains(flag)) return false;
        }
        return true;
    }

    public void SetFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag) || activeFlags.Contains(flag)) return;

        activeFlags.Add(flag);
        OnFlagSet?.Invoke(flag);
        Debug.Log($"[CaseManager] Flag set: {flag}");

        foreach (EvidenceData item in Database.evidence)
        {
            if (item.era == "STARTING_INVENTORY" && !collectedEvidenceIds.Contains(item.id) && AreFlagsMet(item.requires_flags))
            {
                collectedEvidenceIds.Add(item.id);
                QueueNotification($"CASE FILE UNLOCKED: {item.name}");
                OnEvidenceCollected?.Invoke(item);
            }
        }

        SaveProgress();
    }

    public bool IsEvidenceCollected(string id) => collectedEvidenceIds.Contains(id);
    public bool IsDeductionUnlocked(string id) => unlockedDeductionIds.Contains(id);

    public IReadOnlyCollection<string> GetCollectedEvidenceIds() => collectedEvidenceIds;
    public IReadOnlyCollection<string> GetUnlockedDeductionIds() => unlockedDeductionIds;

    public Texture2D GetEvidencePhoto(string id)
    {
        evidencePhotos.TryGetValue(id, out Texture2D tex);
        return tex;
    }

    public bool CollectEvidence(string id, Texture2D capturedPhoto = null)
    {
        if (!evidenceLookup.TryGetValue(id, out EvidenceData data))
        {
            Debug.LogWarning($"[CaseManager] Unknown evidence ID: {id}");
            return false;
        }

        if (!AreFlagsMet(data.requires_flags))
            return false;

        if (capturedPhoto != null)
        {
            if (evidencePhotos.TryGetValue(id, out Texture2D oldTex) && oldTex != null)
                Destroy(oldTex);

            evidencePhotos[id] = capturedPhoto;
        }

        bool isNew = collectedEvidenceIds.Add(id);

        if (data.sets_flags_on_inspect != null)
        {
            foreach (string flag in data.sets_flags_on_inspect)
                SetFlag(flag);
        }

        if (isNew)
        {
            QueueNotification($"EVIDENCE CAPTURED: {data.name}");
            OnEvidenceCollected?.Invoke(data);
        }
        else if (capturedPhoto != null)
        {
            QueueNotification($"PHOTO UPDATED: {data.name}");
        }

        SaveProgress();
        return true;
    }

    public bool TryDeduce(string idA, string idB, out DeductionData unlocked)
    {
        unlocked = null;
        if (idA == idB) return false;

        foreach (DeductionData ded in Database.deductions)
        {
            if (ded.inputs.Count != 2) continue;

            bool match = (ded.inputs[0] == idA && ded.inputs[1] == idB) ||
                         (ded.inputs[0] == idB && ded.inputs[1] == idA);

            if (!match) continue;
            if (!AreFlagsMet(ded.requires_flags)) continue;

            unlocked = ded;

            if (unlockedDeductionIds.Add(ded.id))
            {
                if (ded.sets_flags != null)
                {
                    foreach (string flag in ded.sets_flags)
                        SetFlag(flag);
                }

                QueueNotification(ded.is_gate ? $"NEW BREAKTHROUGH: {ded.conclusion}" : $"DEDUCTION: {ded.conclusion}");
                OnDeductionUnlocked?.Invoke(ded);
                SaveProgress();
            }
            return true;
        }

        return false;
    }

    // Testing helper so you can preview the Endgame Memoir immediately without placing all 40 clues first
    public void DebugUnlockEndgameForTesting()
    {
        string[] testFlags = {
            "era_2006_unlocked", "era_2016_unlocked", "era_2004_unlocked",
            "pi_identity_confirmed", "pi_memoir_unlocked", "diary_2004_unlocked"
        };
        foreach (string f in testFlags) SetFlag(f);

        string[] testDeductions = {
            "DED_A1", "DED_C3", "DED_D7", "DED_E1",
            "DED_F1", "DED_F3", "DED_F4", "DED_F6", "DED_F7"
        };
        foreach (string d in testDeductions) unlockedDeductionIds.Add(d);

        SaveProgress();
        QueueNotification("[DEBUG] Endgame deductions & PI's Memoir unlocked! Open Corkboard [TAB].");
    }

    public void QueueNotification(string message)
    {
        notificationQueue.Enqueue(message);
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(currentNotification)) return;

        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true,
            padding = new RectOffset(14, 14, 10, 10)
        };

        float width = 420f;
        float height = 56f;
        GUI.Box(new Rect(Screen.width - width - 20f, 20f, width, height), currentNotification, style);
    }
}