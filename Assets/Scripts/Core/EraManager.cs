using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EraManager : MonoBehaviour
{
    public static EraManager Instance { get; private set; }
    public static bool IsTransitioning { get; private set; }

    [Header("Additive Scene Names (Must match Assets/Scenes)")]
    public string era2024Scene = "Era_2024";
    public string era2006Scene = "Era_2006";
    public string era2016Scene = "Era_2016";
    public string era2004Scene = "Era_2004";

    [Header("Transition")]
    public float fadeDuration = 0.45f;
	
	[Header("Wardrobe Safe Zone (Prevents getting stuck in era furniture)")]
	public CharacterController playerController;
	public Vector3 wardrobeExitPosition = new Vector3(-4.0f, 1.0f, 3.6f);
	public bool resetPlayerToWardrobeOnJump = true;
    
	public string CurrentEraId { get; private set; } = "ERA_2024";

    private Dictionary<string, string> eraToScene = new();
    private string currentSceneName = "";
    private float fadeAlpha = 0f;
    private Texture2D blackTexture;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        eraToScene["ERA_2024"] = era2024Scene;
        eraToScene["ERA_2006"] = era2006Scene;
        eraToScene["ERA_2016"] = era2016Scene;
        eraToScene["ERA_2004"] = era2004Scene;

        blackTexture = new Texture2D(1, 1);
        blackTexture.SetPixel(0, 0, Color.black);
        blackTexture.Apply();
    }

    void OnDestroy()
    {
        if (blackTexture != null)
            Destroy(blackTexture);
    }

    void Start()
    {
        StartCoroutine(LoadStartingEraRoutine());
    }

    IEnumerator LoadStartingEraRoutine()
    {
        string targetEra = (CaseManager.Instance != null && eraToScene.ContainsKey(CaseManager.Instance.SavedEraId))
            ? CaseManager.Instance.SavedEraId
            : "ERA_2024";

        string startScene = eraToScene[targetEra];

        if (!Application.CanStreamedLevelBeLoaded(startScene))
        {
            Debug.LogError($"[EraManager] Scene '{startScene}' is missing from File -> Build Profiles -> Scene List!");
            yield break;
        }

        Scene existing = SceneManager.GetSceneByName(startScene);
        if (!existing.isLoaded)
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(startScene, LoadSceneMode.Additive);
            while (loadOp != null && !loadOp.isDone)
                yield return null;
        }

        Scene loaded = SceneManager.GetSceneByName(startScene);
        if (loaded.IsValid())
            SceneManager.SetActiveScene(loaded);

        CurrentEraId = targetEra;
        currentSceneName = startScene;
    }

    public void TravelToEra(string targetEraId)
    {
        if (IsTransitioning || targetEraId == CurrentEraId) return;

        if (!eraToScene.TryGetValue(targetEraId, out string targetScene))
        {
            Debug.LogError($"[EraManager] Unknown era ID: {targetEraId}");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError($"[EraManager] Add '{targetScene}' to File -> Build Profiles -> Scene List!");
            CaseManager.Instance?.QueueNotification($"Missing scene '{targetScene}' in Build Profiles!");
            return;
        }

        StartCoroutine(TransitionRoutine(targetEraId, targetScene));
    }

    IEnumerator TransitionRoutine(string targetEraId, string targetSceneName)
    {
        IsTransitioning = true;

        // 1. Fade to black
        yield return Fade(0f, 1f);

        // 2. Unload current era scene
        if (!string.IsNullOrEmpty(currentSceneName))
        {
            Scene oldScene = SceneManager.GetSceneByName(currentSceneName);
            if (oldScene.IsValid() && oldScene.isLoaded)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(oldScene);
                while (unloadOp != null && !unloadOp.isDone)
                    yield return null;
            }
        }

        // 3. Load target era scene additively
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Additive);
        while (loadOp != null && !loadOp.isDone)
            yield return null;

        Scene newScene = SceneManager.GetSceneByName(targetSceneName);
        if (newScene.IsValid())
            SceneManager.SetActiveScene(newScene);

        CurrentEraId = targetEraId;
        currentSceneName = targetSceneName;
		
		if (CaseManager.Instance != null)
        {
            CaseManager.Instance.SavedEraId = targetEraId;
            CaseManager.Instance.SaveProgress();
        }
	
		
		if (resetPlayerToWardrobeOnJump && playerController != null)
		{
			playerController.enabled = false;
			playerController.transform.position = wardrobeExitPosition;
			playerController.enabled = true;
		}
        // 4. Fade back in
        yield return Fade(1f, 0f);

        IsTransitioning = false;

        // Notify player of arrival
        EraData eraInfo = GetEraData(targetEraId);
        if (eraInfo != null)
            CaseManager.Instance?.QueueNotification($"TIME JUMP: {eraInfo.year} — {eraInfo.name}");
    }

    IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            fadeAlpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            yield return null;
        }
        fadeAlpha = to;
    }

    public EraData GetEraData(string eraId)
    {
        if (CaseManager.Instance == null || CaseManager.Instance.Database == null) return null;
        foreach (EraData era in CaseManager.Instance.Database.eras)
        {
            if (era.id == eraId) return era;
        }
        return null;
    }

    void OnGUI()
    {
        // Top-left active era badge (hidden while corkboard is open)
        if (!DeductionBoardUI.IsOpen && !IsTransitioning)
        {
            EraData current = GetEraData(CurrentEraId);
            string label = current != null
                ? $"ERA: {current.year} — {current.name}   |   [TAB] Corkboard"
                : $"ERA: {CurrentEraId}";

            GUI.Box(new Rect(20f, 20f, 380f, 32f), label);
        }

        // Fullscreen fade curtain during time jump
        if (fadeAlpha > 0.01f && blackTexture != null)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fadeAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), blackTexture);
            GUI.color = prev;
        }
    }
}