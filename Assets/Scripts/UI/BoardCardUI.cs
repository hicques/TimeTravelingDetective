using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BoardCardUI : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IPointerClickHandler
{
    public string CardId { get; private set; }
    public bool IsDeduction { get; private set; }
    public RectTransform RectTransform { get; private set; }

    private Canvas rootCanvas;
    private RectTransform dragBounds;
    private Image borderImage;
    private RawImage photoDisplay;
    private GameObject photoFrame;
    private Text bodyText;

    private Action<BoardCardUI> onClicked;
    private Action onMoved;

    private bool wasDragged = false;
    private Color normalBorderColor;

    public void Initialize(
        string id,
        string title,
        string subtitle,
        bool isDeduction,
        Texture2D photo,
        Canvas canvas,
        RectTransform bounds,
        Font uiFont,
        Action<BoardCardUI> clickCallback,
        Action moveCallback)
    {
        CardId = id;
        IsDeduction = isDeduction;
        rootCanvas = canvas;
        dragBounds = bounds;
        onClicked = clickCallback;
        onMoved = moveCallback;

        RectTransform = GetComponent<RectTransform>();
        RectTransform.sizeDelta = isDeduction ? new Vector2(220f, 130f) : new Vector2(212f, 180f);

        // Outer border (highlights gold when selected)
        normalBorderColor = isDeduction
            ? new Color(0.75f, 0.58f, 0.15f, 1f)
            : new Color(0.18f, 0.15f, 0.12f, 1f);

        borderImage = gameObject.AddComponent<Image>();
        borderImage.color = normalBorderColor;

        // Inner card background (Polaroid off-white for evidence, warm yellow note for deductions)
        GameObject bgObj = CreateUIObject("Background", transform);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(4f, 4f);
        bgRect.offsetMax = new Vector2(-4f, -4f);

        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = isDeduction
            ? new Color(0.98f, 0.92f, 0.60f, 1f)
            : new Color(0.95f, 0.93f, 0.89f, 1f);
        bgImg.raycastTarget = false;

        // Red pushpin at top center
        GameObject pinObj = CreateUIObject("PushPin", transform);
        RectTransform pinRect = pinObj.GetComponent<RectTransform>();
        pinRect.anchorMin = new Vector2(0.5f, 1f);
        pinRect.anchorMax = new Vector2(0.5f, 1f);
        pinRect.sizeDelta = new Vector2(16f, 16f);
        pinRect.anchoredPosition = new Vector2(0f, -6f);

        Image pinImg = pinObj.AddComponent<Image>();
        pinImg.color = new Color(0.82f, 0.12f, 0.12f, 1f);
        pinImg.raycastTarget = false;

        if (!isDeduction)
        {
            // 16:9 photo window (matches 1280x720 camera captures)
            photoFrame = CreateUIObject("PhotoFrame", bgObj.transform);
            RectTransform pfRect = photoFrame.GetComponent<RectTransform>();
            pfRect.anchorMin = new Vector2(0.5f, 1f);
            pfRect.anchorMax = new Vector2(0.5f, 1f);
            pfRect.pivot = new Vector2(0.5f, 1f);
            pfRect.sizeDelta = new Vector2(188f, 106f);
            pfRect.anchoredPosition = new Vector2(0f, -14f);

            Image pfBg = photoFrame.AddComponent<Image>();
            pfBg.color = new Color(0.22f, 0.20f, 0.18f, 1f);
            pfBg.raycastTarget = false;

            GameObject rawObj = CreateUIObject("Photo", photoFrame.transform);
            RectTransform rawRect = rawObj.GetComponent<RectTransform>();
            rawRect.anchorMin = Vector2.zero;
            rawRect.anchorMax = Vector2.one;
            rawRect.offsetMin = Vector2.zero;
            rawRect.offsetMax = Vector2.zero;

            photoDisplay = rawObj.AddComponent<RawImage>();
            photoDisplay.raycastTarget = false;

            // Fallback text inside frame for auto-captured documents / case files without photos
            GameObject docTextObj = CreateUIObject("DocFallbackText", photoFrame.transform);
            RectTransform dtRect = docTextObj.GetComponent<RectTransform>();
            dtRect.anchorMin = Vector2.zero;
            dtRect.anchorMax = Vector2.one;
            dtRect.offsetMin = new Vector2(8f, 8f);
            dtRect.offsetMax = new Vector2(-8f, -8f);

            bodyText = docTextObj.AddComponent<Text>();
            bodyText.font = uiFont;
            bodyText.fontSize = 11;
            bodyText.color = new Color(0.92f, 0.89f, 0.82f, 1f);
            bodyText.alignment = TextAnchor.MiddleCenter;
            bodyText.text = $"[FILE: {id}]\n{subtitle}";
            bodyText.raycastTarget = false;

            UpdatePhoto(photo);

            // Polaroid bottom caption
            GameObject titleObj = CreateUIObject("Title", bgObj.transform);
            RectTransform tRect = titleObj.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0f, 0f);
            tRect.anchorMax = new Vector2(1f, 0f);
            tRect.pivot = new Vector2(0.5f, 0f);
            tRect.sizeDelta = new Vector2(-12f, 44f);
            tRect.anchoredPosition = new Vector2(0f, 4f);

            Text titleText = titleObj.AddComponent<Text>();
            titleText.font = uiFont;
            titleText.fontSize = 13;
            titleText.fontStyle = FontStyle.Bold;
            titleText.color = new Color(0.12f, 0.12f, 0.12f, 1f);
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.text = title;
            titleText.raycastTarget = false;
        }
        else
        {
            // Deduction sticky-note layout
            GameObject tagObj = CreateUIObject("Tag", bgObj.transform);
            RectTransform tagRect = tagObj.GetComponent<RectTransform>();
            tagRect.anchorMin = new Vector2(0f, 1f);
            tagRect.anchorMax = new Vector2(1f, 1f);
            tagRect.pivot = new Vector2(0.5f, 1f);
            tagRect.sizeDelta = new Vector2(-12f, 22f);
            tagRect.anchoredPosition = new Vector2(0f, -14f);

            Text tagText = tagObj.AddComponent<Text>();
            tagText.font = uiFont;
            tagText.fontSize = 11;
            tagText.fontStyle = FontStyle.Bold;
            tagText.color = new Color(0.55f, 0.1f, 0.1f, 1f);
            tagText.alignment = TextAnchor.MiddleCenter;
            tagText.text = $"DEDUCTION ({id})";
            tagText.raycastTarget = false;

            GameObject conclObj = CreateUIObject("Conclusion", bgObj.transform);
            RectTransform cRect = conclObj.GetComponent<RectTransform>();
            cRect.anchorMin = Vector2.zero;
            cRect.anchorMax = Vector2.one;
            cRect.offsetMin = new Vector2(10f, 8f);
            cRect.offsetMax = new Vector2(-10f, -34f);

            Text conclText = conclObj.AddComponent<Text>();
            conclText.font = uiFont;
            conclText.fontSize = 12;
            conclText.color = new Color(0.12f, 0.10f, 0.08f, 1f);
            conclText.alignment = TextAnchor.MiddleCenter;
            conclText.text = title;
            conclText.raycastTarget = false;
        }
    }

    public void UpdatePhoto(Texture2D photo)
    {
        if (photoDisplay == null) return;

        bool hasPhoto = photo != null;
        photoDisplay.enabled = hasPhoto;
        if (hasPhoto)
            photoDisplay.texture = photo;

        if (bodyText != null)
            bodyText.enabled = !hasPhoto;
    }

    public void SetSelected(bool selected)
    {
        if (borderImage != null)
            borderImage.color = selected ? new Color(1f, 0.78f, 0.1f, 1f) : normalBorderColor;
    }

    public Vector2 GetPinPosition()
    {
        return RectTransform.anchoredPosition + new Vector2(0f, RectTransform.sizeDelta.y * 0.5f - 8f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        wasDragged = false;
        transform.SetAsLastSibling(); // Bring card to front
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        wasDragged = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (rootCanvas == null || dragBounds == null) return;

        RectTransform.anchoredPosition += eventData.delta / rootCanvas.scaleFactor;

        // Keep card inside corkboard borders
        Vector2 halfBounds = dragBounds.rect.size * 0.5f;
        Vector2 halfCard = RectTransform.sizeDelta * 0.5f;
        Vector2 pos = RectTransform.anchoredPosition;

        pos.x = Mathf.Clamp(pos.x, -halfBounds.x + halfCard.x + 10f, halfBounds.x - halfCard.x - 10f);
        pos.y = Mathf.Clamp(pos.y, -halfBounds.y + halfCard.y + 10f, halfBounds.y - halfCard.y - 10f);
        RectTransform.anchoredPosition = pos;

        onMoved?.Invoke();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (wasDragged) return;
        onClicked?.Invoke(this);
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }
}