using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

// NEW. Small helpers that build UI from code, so new screens (character select, settings,
// how to play, fear meter, memory text) need no prefab or scene setup.
public static class RuntimeUI
{
    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    public static void Stretch(RectTransform r, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    {
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax;
    }

    public static void Fill(RectTransform r)
    {
        Stretch(r, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    }

    // anchor = point on the parent, pos = offset in pixels (1920x1080 reference), size in pixels
    public static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = anchor;
        r.anchoredPosition = pos; r.sizeDelta = size;
    }

    public static Image Box(string name, Transform parent, Color color, bool blocksClicks = false)
    {
        RectTransform r = Rect(name, parent);
        Image img = r.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = blocksClicks;
        return img;
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
    {
        RectTransform r = Rect(name, parent);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    public static Button Button(string label, Transform parent, Color background, Action onClick, float fontSize = 30f)
    {
        RectTransform r = Rect("Button " + label, parent);
        Image img = r.gameObject.AddComponent<Image>();
        img.color = background;
        Button b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => ProceduralSfx.Play2D("click", 0.6f));
        if (onClick != null) b.onClick.AddListener(() => onClick());
        TextMeshProUGUI t = Text("Label", r, label, fontSize, Color.white, TextAlignmentOptions.Center);
        Fill(t.rectTransform);
        return b;
    }
}
