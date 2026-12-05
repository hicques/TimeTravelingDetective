using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class DeductionBoardUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private Canvas rootCanvas;
    private GameObject boardPanel;
    private RectTransform boardArea;
    private RectTransform linesContainer;
    private RectTransform cardsContainer;

    private Text eraStatusText;
    private Text inspectorTitleText;
    private Text inspectorBodyText;
    private Text feedbackText;

    private Button memoirButton;
    private Image memoirButtonImage;
    private Text memoirButtonText;

    private Font uiFont;

    private Dictionary<string, BoardCardUI> spawnedCards = new();
    private List<StringLink> redStrings = new();

    private BoardCardUI selectedCard;
    private int autoPlaceIndex = 0;

    private struct StringLink
    {
        public string fromId;
        public string toId;
        public RectTransform lineRect;
    }

    void OnDestroy()
    {
        IsOpen = false;
    }

    void Start()
    {
        rootCanvas = GetComponent<Canvas>();
        if (rootCanvas == null)
        {
            Debug.LogError("[DeductionBoardUI] Attach this script directly to your Canvas object!");
            return;
        }

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        LoadFont();
        BuildCorkboardLayout();
        SetBoardOpen(false);
    }

    void LoadFont()
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null)
            uiFont = Font.CreateDynamicFontFromOSFont("Arial", 14);
    }

    void Update()
    {
        if (PlayerInteractor.IsReadingDocument || AntiqueWardrobe.IsMenuOpen || EraManager.IsTransitioning || KeypadLock.IsKeypadOpen || EndgameMemoirUI.IsOpen)
			return;

        bool pressedToggle = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            pressedToggle = Keyboard.current.tabKey.wasPressedThisFrame ||
                            (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame);
        }
#else
        pressedToggle = Input.GetKeyDown(KeyCode.Tab) || (IsOpen && Input.GetKeyDown(KeyCode.Escape));
#endif

        if (pressedToggle)
            SetBoardOpen(!IsOpen);
    }

    public void SetBoardOpen(bool open)
    {
        IsOpen = open;
        if (boardPanel != null)
            boardPanel.SetActive(open);

        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;

        if (open)
        {
            ClearSelection();
            RefreshBoard();
        }
    }

    void RefreshBoard()
    {
        if (CaseManager.Instance == null) return;

        UpdateEraBar();
        UpdateMemoirButton();

        foreach (string evId in CaseManager.Instance.GetCollectedEvidenceIds())
        {
            Texture2D photo = CaseManager.Instance.GetEvidencePhoto(evId);

            if (spawnedCards.TryGetValue(evId, out BoardCardUI existingCard))
            {
                existingCard.UpdatePhoto(photo);
                continue;
            }

            EvidenceData data = CaseManager.Instance.GetEvidence(evId);
            if (data == null) continue;

            BoardCardUI card = SpawnCard(evId, data.name, data.summary, false, photo, GetNextGridPosition());
            spawnedCards[evId] = card;
        }

        foreach (string dedId in CaseManager.Instance.GetUnlockedDeductionIds())
        {
            if (spawnedCards.ContainsKey(dedId)) continue;

            DeductionData ded = CaseManager.Instance.GetDeduction(dedId);
            if (ded == null) continue;

            Vector2 spawnPos = GetDeductionSpawnPosition(ded);
            BoardCardUI card = SpawnCard(ded.id, ded.conclusion, "", true, null, spawnPos);
            spawnedCards[ded.id] = card;

            foreach (string inputId in ded.inputs)
                CreateRedString(inputId, ded.id);
        }

        UpdateAllRedStrings();
    }

    void UpdateMemoirButton()
    {
        if (memoirButton == null || CaseManager.Instance == null) return;

        bool canOpen = CaseManager.Instance.CanOpenEndgameMemoir();
        bool solved = CaseManager.Instance.HasFlag("case_solved");

        memoirButton.interactable = canOpen;

        if (solved)
        {
            memoirButtonImage.color = new Color(0.25f, 0.65f, 0.35f, 1f);
            memoirButtonText.text = "CASE CLOSED\nView Epilogue";
        }
        else if (canOpen)
        {
            memoirButtonImage.color = new Color(0.85f, 0.62f, 0.15f, 1f);
            memoirButtonText.text = "OPEN PI'S MEMOIR\n(Final Verification)";
        }
        else
        {
            memoirButtonImage.color = new Color(0.25f, 0.22f, 0.20f, 1f);
            memoirButtonText.text = "PI's Memoir [LOCKED]\n(Solve PI + 2004 Diary)";
        }
    }

    void OnMemoirButtonClicked()
    {
        if (CaseManager.Instance == null || !CaseManager.Instance.CanOpenEndgameMemoir()) return;

        SetBoardOpen(false);
        EndgameMemoirUI.Instance?.OpenMemoir();
    }

    BoardCardUI SpawnCard(string id, string title, string subtitle, bool isDeduction, Texture2D photo, Vector2 pos)
    {
        GameObject cardObj = new GameObject($"Card_{id}", typeof(RectTransform));
        cardObj.transform.SetParent(cardsContainer, false);

        BoardCardUI card = cardObj.AddComponent<BoardCardUI>();
        card.Initialize(id, title, subtitle, isDeduction, photo, rootCanvas, boardArea, uiFont, OnCardClicked, UpdateAllRedStrings);
        card.RectTransform.anchoredPosition = pos;

        return card;
    }

    Vector2 GetNextGridPosition()
    {
        int cols = 6;
        int col = autoPlaceIndex % cols;
        int row = autoPlaceIndex / cols;
        autoPlaceIndex++;

        float startX = -700f;
        float startY = 260f;
        float stepX = 240f;
        float stepY = 205f;

        return new Vector2(startX + col * stepX, startY - (row % 3) * stepY);
    }

    Vector2 GetDeductionSpawnPosition(DeductionData ded)
    {
        if (ded.inputs.Count == 2 &&
            spawnedCards.TryGetValue(ded.inputs[0], out BoardCardUI cardA) &&
            spawnedCards.TryGetValue(ded.inputs[1], out BoardCardUI cardB))
        {
            Vector2 mid = (cardA.RectTransform.anchoredPosition + cardB.RectTransform.anchoredPosition) * 0.5f;
            return mid + new Vector2(0f, -110f);
        }
        return GetNextGridPosition();
    }

    void OnCardClicked(BoardCardUI clicked)
    {
        ShowCardDetails(clicked);

        if (selectedCard == null)
        {
            selectedCard = clicked;
            selectedCard.SetSelected(true);
            SetFeedback($"Selected [{clicked.CardId}]. Click another card to try connecting them.", Color.white);
            return;
        }

        if (selectedCard == clicked)
        {
            ClearSelection();
            SetFeedback("Selection cleared.", Color.white);
            return;
        }

        string idA = selectedCard.CardId;
        string idB = clicked.CardId;

        DeductionData result = null;
        bool matched = CaseManager.Instance != null && CaseManager.Instance.TryDeduce(idA, idB, out result);

        if (matched && result != null)
        {
            bool alreadyUnlocked = spawnedCards.ContainsKey(result.id);
            RefreshBoard();
            SetFeedback(
                alreadyUnlocked
                    ? $"Already deduced: \"{result.conclusion}\""
                    : $"MATCH! {result.conclusion}",
                new Color(0.55f, 1f, 0.55f, 1f));
        }
        else
        {
            SetFeedback("No direct connection between those two clues.", new Color(1f, 0.55f, 0.55f, 1f));
        }

        ClearSelection();
    }

    void ClearSelection()
    {
        if (selectedCard != null)
            selectedCard.SetSelected(false);
        selectedCard = null;
    }

    void ShowCardDetails(BoardCardUI card)
    {
        if (CaseManager.Instance == null) return;

        if (card.IsDeduction)
        {
            DeductionData ded = CaseManager.Instance.GetDeduction(card.CardId);
            if (ded != null)
            {
                inspectorTitleText.text = $"DEDUCTION [{ded.id}]";
                inspectorBodyText.text = ded.conclusion;
            }
        }
        else
        {
            EvidenceData ev = CaseManager.Instance.GetEvidence(card.CardId);
            if (ev != null)
            {
                inspectorTitleText.text = $"{ev.name} [{ev.id} — {ev.era}]";
                inspectorBodyText.text = ev.summary;
            }
        }
    }

    void CreateRedString(string fromId, string toId)
    {
        GameObject lineObj = new GameObject($"String_{fromId}_{toId}", typeof(RectTransform));
        lineObj.transform.SetParent(linesContainer, false);

        Image lineImg = lineObj.AddComponent<Image>();
        lineImg.color = new Color(0.85f, 0.12f, 0.12f, 0.92f);
        lineImg.raycastTarget = false;

        redStrings.Add(new StringLink
        {
            fromId = fromId,
            toId = toId,
            lineRect = lineObj.GetComponent<RectTransform>()
        });
    }

    void UpdateAllRedStrings()
    {
        foreach (StringLink link in redStrings)
        {
            if (!spawnedCards.TryGetValue(link.fromId, out BoardCardUI fromCard) ||
                !spawnedCards.TryGetValue(link.toId, out BoardCardUI toCard))
                continue;

            Vector2 posA = fromCard.GetPinPosition();
            Vector2 posB = toCard.GetPinPosition();
            Vector2 dir = posB - posA;

            link.lineRect.anchoredPosition = posA + dir * 0.5f;
            link.lineRect.sizeDelta = new Vector2(dir.magnitude, 4f);
            link.lineRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }
    }

    void UpdateEraBar()
    {
        if (CaseManager.Instance == null || eraStatusText == null) return;

        string e24 = CaseManager.Instance.HasFlag("era_2024_unlocked") ? "[2024: OPEN]" : "[2024: LOCKED]";
        string e06 = CaseManager.Instance.HasFlag("era_2006_unlocked") ? "[2006: OPEN]" : "[2006: LOCKED]";
        string e16 = CaseManager.Instance.HasFlag("era_2016_unlocked") ? "[2016: OPEN]" : "[2016: LOCKED]";
        string e04 = CaseManager.Instance.HasFlag("era_2004_unlocked") ? "[2004: OPEN]" : "[2004: LOCKED]";

        eraStatusText.text = $"TIMELINE ERAS:   {e24}   {e06}   {e16}   {e04}";
    }

    void SetFeedback(string message, Color color)
    {
        if (feedbackText == null) return;
        feedbackText.text = message;
        feedbackText.color = color;
    }

    void BuildCorkboardLayout()
    {
        boardPanel = CreateUIObject("CorkboardRoot", transform);
        StretchFull(boardPanel.GetComponent<RectTransform>());
        boardPanel.AddComponent<Image>().color = new Color(0.14f, 0.09f, 0.06f, 0.96f);

        GameObject topBar = CreateUIObject("TopBar", boardPanel.transform);
        RectTransform topRect = topBar.GetComponent<RectTransform>();
        topRect.anchorMin = new Vector2(0f, 1f);
        topRect.anchorMax = new Vector2(1f, 1f);
        topRect.pivot = new Vector2(0.5f, 1f);
        topRect.sizeDelta = new Vector2(0f, 64f);
        topBar.AddComponent<Image>().color = new Color(0.09f, 0.06f, 0.04f, 1f);

        Text headerText = CreateText("HeaderTitle", topBar.transform, "CASE DEDUCTION BOARD   |   Click 2 cards to connect   |   Drag to arrange   |   [TAB] Close", 20, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
        headerText.rectTransform.offsetMin = new Vector2(24f, 0f);

        eraStatusText = CreateText("EraStatus", topBar.transform, "", 18, FontStyle.Bold, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.45f, 1f));
        eraStatusText.rectTransform.offsetMax = new Vector2(-24f, 0f);

        GameObject corkObj = CreateUIObject("CorkSurface", boardPanel.transform);
        boardArea = corkObj.GetComponent<RectTransform>();
        boardArea.anchorMin = Vector2.zero;
        boardArea.anchorMax = Vector2.one;
        boardArea.offsetMin = new Vector2(20f, 130f);
        boardArea.offsetMax = new Vector2(-20f, -74f);
        corkObj.AddComponent<Image>().color = new Color(0.45f, 0.31f, 0.19f, 1f);
        corkObj.AddComponent<RectMask2D>();

        GameObject linesObj = CreateUIObject("RedStringsLayer", corkObj.transform);
        linesContainer = linesObj.GetComponent<RectTransform>();
        StretchFull(linesContainer);

        GameObject cardsObj = CreateUIObject("CardsLayer", corkObj.transform);
        cardsContainer = cardsObj.GetComponent<RectTransform>();
        StretchFull(cardsContainer);

        // Bottom Inspector & Endgame Memoir Button Bar
        GameObject bottomBar = CreateUIObject("BottomInspector", boardPanel.transform);
        RectTransform botRect = bottomBar.GetComponent<RectTransform>();
        botRect.anchorMin = new Vector2(0f, 0f);
        botRect.anchorMax = new Vector2(1f, 0f);
        botRect.pivot = new Vector2(0.5f, 0f);
        botRect.sizeDelta = new Vector2(0f, 120f);
        bottomBar.AddComponent<Image>().color = new Color(0.09f, 0.06f, 0.04f, 1f);

        inspectorTitleText = CreateText("InspectorTitle", bottomBar.transform, "Select a clue card to inspect details.", 19, FontStyle.Bold, TextAnchor.UpperLeft, new Color(1f, 0.85f, 0.45f, 1f));
        inspectorTitleText.rectTransform.offsetMin = new Vector2(24f, 52f);
        inspectorTitleText.rectTransform.offsetMax = new Vector2(-340f, -12f);

        inspectorBodyText = CreateText("InspectorBody", bottomBar.transform, "", 16, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.9f, 1f));
        inspectorBodyText.rectTransform.offsetMin = new Vector2(24f, 34f);
        inspectorBodyText.rectTransform.offsetMax = new Vector2(-340f, -42f);

        feedbackText = CreateText("FeedbackText", bottomBar.transform, "Click two cards to test a connection.", 16, FontStyle.Bold, TextAnchor.LowerLeft, Color.white);
        feedbackText.rectTransform.offsetMin = new Vector2(24f, 10f);
        feedbackText.rectTransform.offsetMax = new Vector2(-340f, -88f);

        // Right-side Endgame Memoir Button
        GameObject memoirBtnObj = CreateUIObject("MemoirButton", bottomBar.transform);
        RectTransform mRect = memoirBtnObj.GetComponent<RectTransform>();
        mRect.anchorMin = new Vector2(1f, 0.5f);
        mRect.anchorMax = new Vector2(1f, 0.5f);
        mRect.pivot = new Vector2(1f, 0.5f);
        mRect.sizeDelta = new Vector2(290f, 80f);
        mRect.anchoredPosition = new Vector2(-24f, 0f);

        memoirButtonImage = memoirBtnObj.AddComponent<Image>();
        memoirButton = memoirBtnObj.AddComponent<Button>();
        memoirButton.onClick.AddListener(OnMemoirButtonClicked);

        memoirButtonText = CreateText("MemoirBtnLabel", memoirBtnObj.transform, "", 16, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
    }

    Text CreateText(string name, Transform parent, string content, int size, FontStyle style, TextAnchor align, Color color)
    {
        GameObject obj = CreateUIObject(name, parent);
        StretchFull(obj.GetComponent<RectTransform>());
        Text t = obj.AddComponent<Text>();
        t.font = uiFont;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = color;
        t.text = content;
        t.raycastTarget = false;
        return t;
    }

    static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}