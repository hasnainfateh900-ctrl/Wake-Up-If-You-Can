using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// NEW. A dialogue box that builds its own UI at runtime (no prefab or scene setup needed).
// Used by FinalDreamDirector for the conversation with the Keeper in Dream 3.
//  - Typewriter text; click / Space / Enter skips the typing, then continues.
//  - Choice buttons (click them or press 1, 2, 3).
//  - Full-screen fades and flashes, and centred story lines for the endings.
//  - Uses real (unscaled) time, so it keeps working even if the game is paused.
public class DialogueUI : MonoBehaviour
{
    public Color panelColor = new Color(0.03f, 0.04f, 0.06f, 0.9f);
    public Color speakerColor = new Color(0.96f, 0.73f, 0.26f, 1f);
    public Color choiceColor = new Color(0.36f, 0.18f, 0.82f, 0.95f);
    public float charactersPerSecond = 40f;

    private RectTransform panel;
    private TextMeshProUGUI speakerText;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI hintText;
    private TextMeshProUGUI centerText;
    private RectTransform choiceRoot;
    private Image fullscreen;
    private readonly List<GameObject> choiceButtons = new List<GameObject>();

    public static DialogueUI Create()
    {
        return new GameObject("DialogueUI").AddComponent<DialogueUI>();
    }

    void Awake()
    {
        Build();
        SetPanelVisible(false);
    }

    // ---------- public API ----------

    public void SetPanelVisible(bool visible)
    {
        panel.gameObject.SetActive(visible);
        if (!visible) ClearChoices();
    }

    public IEnumerator ShowLine(string speaker, string text)
    {
        SetPanelVisible(true);
        ClearChoices();
        hintText.gameObject.SetActive(true);
        speakerText.text = speaker;
        bodyText.text = text;
        bodyText.maxVisibleCharacters = 0;
        VoiceOver.Speak(text);

        yield return null; // ignore the click that opened this line
        float shown = 0f;
        int total = text.Length;
        while (bodyText.maxVisibleCharacters < total)
        {
            if (ContinuePressed())
            {
                bodyText.maxVisibleCharacters = total;
                yield return null;
                break;
            }
            shown += Time.unscaledDeltaTime * charactersPerSecond;
            bodyText.maxVisibleCharacters = Mathf.Min(total, (int)shown);
            yield return null;
        }

        while (!ContinuePressed())
            yield return null;
        yield return null;
    }

    public IEnumerator ShowChoices(string speaker, string text, string[] options, Action<int> onPicked)
    {
        SetPanelVisible(true);
        hintText.gameObject.SetActive(false);
        speakerText.text = speaker;
        bodyText.text = text;
        bodyText.maxVisibleCharacters = 99999;
        VoiceOver.Speak(text);

        int picked = -1;
        ClearChoices();
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            choiceButtons.Add(MakeButton((i + 1) + ".  " + options[i], () => picked = index));
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        yield return null;
        while (picked < 0)
        {
            int key = NumberPressed();
            if (key >= 1 && key <= options.Length) picked = key - 1;
            yield return null;
        }

        ClearChoices();
        // you say your answer out loud
        float said = VoiceOver.Speak(options[picked]);
        if (said > 0f) yield return new WaitForSecondsRealtime(Mathf.Min(said, 4f));
        if (onPicked != null) onPicked(picked);
        yield return null;
    }

    public IEnumerator Fade(Color target, float duration)
    {
        Color start = fullscreen.color;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            fullscreen.color = Color.Lerp(start, target, Mathf.Clamp01(t / duration));
            yield return null;
        }
        fullscreen.color = target;
    }

    public IEnumerator Flash(Color color)
    {
        yield return Fade(color, 0.12f);
        yield return Fade(new Color(color.r, color.g, color.b, 0f), 0.8f);
    }

    public IEnumerator ShowCenterLines(string[] lines, Color textColor, float holdSeconds)
    {
        SetPanelVisible(false);
        foreach (string line in lines)
        {
            centerText.text = line;
            float voice = VoiceOver.Speak(line);
            yield return FadeCenterText(textColor, 0f, 1f, 0.9f);
            yield return WaitRealtime(Mathf.Max(holdSeconds, voice - 0.6f));
            yield return FadeCenterText(textColor, 1f, 0f, 0.9f);
        }
        centerText.text = "";
    }

    // ---------- helpers ----------

    IEnumerator FadeCenterText(Color c, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            centerText.color = new Color(c.r, c.g, c.b, Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)));
            yield return null;
        }
        centerText.color = new Color(c.r, c.g, c.b, to);
    }

    IEnumerator WaitRealtime(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
    }

    bool ContinuePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) ||
               (mouse != null && mouse.leftButton.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
#endif
    }

    int NumberPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return 0;
        if (kb.digit1Key.wasPressedThisFrame) return 1;
        if (kb.digit2Key.wasPressedThisFrame) return 2;
        if (kb.digit3Key.wasPressedThisFrame) return 3;
        return 0;
#else
        if (Input.GetKeyDown(KeyCode.Alpha1)) return 1;
        if (Input.GetKeyDown(KeyCode.Alpha2)) return 2;
        if (Input.GetKeyDown(KeyCode.Alpha3)) return 3;
        return 0;
#endif
    }

    void ClearChoices()
    {
        foreach (GameObject b in choiceButtons)
            if (b != null) Destroy(b);
        choiceButtons.Clear();
    }

    RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform r, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    {
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax;
    }

    TextMeshProUGUI NewText(string name, Transform parent, float size, Color color, TextAlignmentOptions align)
    {
        RectTransform r = NewRect(name, parent);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    GameObject MakeButton(string label, Action onClick)
    {
        RectTransform r = NewRect("Choice", choiceRoot);
        Image img = r.gameObject.AddComponent<Image>();
        img.color = choiceColor;
        Button b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => { ProceduralSfx.Play2D("click", 0.6f); onClick(); });
        LayoutElement le = r.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 72;

        TextMeshProUGUI t = NewText("Label", r, 30, Color.white, TextAlignmentOptions.Center);
        Stretch(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(18, 0), new Vector2(-18, 0));
        t.text = label;
        return r.gameObject;
    }

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        RectTransform fade = NewRect("Fade", transform);
        Stretch(fade, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fullscreen = fade.gameObject.AddComponent<Image>();
        fullscreen.color = new Color(0f, 0f, 0f, 0f);
        fullscreen.raycastTarget = false;

        centerText = NewText("CenterText", transform, 50, Color.white, TextAlignmentOptions.Center);
        Stretch(centerText.rectTransform, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.7f), Vector2.zero, Vector2.zero);
        centerText.text = "";

        panel = NewRect("Panel", transform);
        Stretch(panel, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.34f), Vector2.zero, Vector2.zero);
        Image bg = panel.gameObject.AddComponent<Image>();
        bg.color = panelColor;

        speakerText = NewText("Speaker", panel, 40, speakerColor, TextAlignmentOptions.TopLeft);
        Stretch(speakerText.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -84), new Vector2(-40, -22));
        speakerText.fontStyle = FontStyles.Bold;

        bodyText = NewText("Body", panel, 34, Color.white, TextAlignmentOptions.TopLeft);
        Stretch(bodyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(40, 56), new Vector2(-40, -92));

        hintText = NewText("Hint", panel, 22, new Color(1f, 1f, 1f, 0.6f), TextAlignmentOptions.BottomRight);
        Stretch(hintText.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(40, 14), new Vector2(-40, 50));
        hintText.text = "Click or press Space";

        choiceRoot = NewRect("Choices", transform);
        Stretch(choiceRoot, new Vector2(0.28f, 0.37f), new Vector2(0.72f, 0.64f), Vector2.zero, Vector2.zero);
        VerticalLayoutGroup vl = choiceRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.spacing = 16;
        vl.childAlignment = TextAnchor.LowerCenter;
        vl.childControlHeight = true;
        vl.childControlWidth = true;
        vl.childForceExpandHeight = false;
        vl.childForceExpandWidth = true;
    }
}
