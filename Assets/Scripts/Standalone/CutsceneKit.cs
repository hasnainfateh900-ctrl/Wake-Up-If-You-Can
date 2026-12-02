using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

// STANDALONE (v10). Shared pieces for the code-built cutscenes: simple props, a screen
// overlay (subtitles, fades, eyelids, notification cards) and video playback.
public static class CutsceneKit
{
    public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = Look.Solid(name, parent, Look.Primitive(type), mat, pos, Quaternion.identity, size);
        return go;
    }

    public static Light PointLight(Transform parent, Vector3 pos, Color color, float range, float intensity, bool shadows = false)
    {
        GameObject go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = color; l.range = range; l.intensity = intensity;
        if (shadows) l.shadows = LightShadows.Soft;
        return l;
    }

    public static Camera MakeCamera(Color background)
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        Camera cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 55f;
        go.AddComponent<AudioListener>();
        return cam;
    }

    public static AudioSource Loop(GameObject host, string clip, float volume)
    {
        AudioClip c = ProceduralSfx.Get(clip);
        if (c == null) return null;
        AudioSource a = host.AddComponent<AudioSource>();
        a.clip = c; a.loop = true; a.volume = volume; a.spatialBlend = 0f;
        // If the object is still switched off (a dream being built), let Unity start the
        // sound when it switches on, instead of calling Play() on a disabled source.
        a.playOnAwake = true;
        if (host.activeInHierarchy) a.Play();
        return a;
    }

    public static bool SkipPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0);
#endif
    }

    // Plays a video full screen; returns when it ends or the player skips.
    public static IEnumerator PlayVideo(Camera cam, VideoClip clip) { return VideoCutscene.Play(cam, clip); }
}

// Screen overlay for cutscenes: subtitle, full-screen fade, eyelids, notification cards.
public class CutsceneScreen
{
    public Canvas canvas;
    public Image fade, eyelidTop, eyelidBottom, tint;
    public TextMeshProUGUI subtitle, center, hint;
    RectTransform cards;

    public CutsceneScreen()
    {
        canvas = RuntimeUI.CreateCanvas("CutsceneUI", 60);
        cards = RuntimeUI.Rect("Cards", canvas.transform); RuntimeUI.Fill(cards);

        tint = RuntimeUI.Box("Tint", canvas.transform, new Color(0.6f, 0f, 0.05f, 0f)); RuntimeUI.Fill(tint.rectTransform);

        eyelidTop = RuntimeUI.Box("EyelidTop", canvas.transform, Color.black);
        RuntimeUI.Stretch(eyelidTop.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 1.5f), Vector2.zero, Vector2.zero);
        eyelidBottom = RuntimeUI.Box("EyelidBottom", canvas.transform, Color.black);
        RuntimeUI.Stretch(eyelidBottom.rectTransform, new Vector2(0, -0.5f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero);
        Eyelids(0f);

        subtitle = RuntimeUI.Text("Subtitle", canvas.transform, "", 40, new Color(1f, 1f, 1f, 0f), TextAlignmentOptions.Center);
        subtitle.fontStyle = FontStyles.Italic;
        RuntimeUI.Place(subtitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(1500, 140));

        fade = RuntimeUI.Box("Fade", canvas.transform, Color.black); RuntimeUI.Fill(fade.rectTransform);

        center = RuntimeUI.Text("Center", canvas.transform, "", 52, new Color(1, 1, 1, 0), TextAlignmentOptions.Center);
        RuntimeUI.Stretch(center.rectTransform, Vector2.zero, Vector2.one, new Vector2(200, 0), new Vector2(-200, 0));

        hint = RuntimeUI.Text("Hint", canvas.transform, "Space / click to skip", 22, new Color(1, 1, 1, 0.45f), TextAlignmentOptions.Right);
        RuntimeUI.Place(hint.rectTransform, new Vector2(1, 0), new Vector2(-30, 24), new Vector2(500, 40));
    }

    // 0 = eyes open, 1 = closed
    public void Eyelids(float closed)
    {
        float k = Mathf.Clamp01(closed) * 0.5f;
        RuntimeUI.Stretch(eyelidTop.rectTransform, new Vector2(0, 1f - k), new Vector2(1, 1.5f), Vector2.zero, Vector2.zero);
        RuntimeUI.Stretch(eyelidBottom.rectTransform, new Vector2(0, -0.5f), new Vector2(1, k), Vector2.zero, Vector2.zero);
    }

    public IEnumerator FadeTo(Color c, float seconds)
    {
        Color start = fade.color;
        float t = 0f;
        while (t < seconds) { t += Time.deltaTime; fade.color = Color.Lerp(start, c, t / seconds); yield return null; }
        fade.color = c;
    }

    public IEnumerator Say(string line, float seconds, Color? color = null)
    {
        Color c = color ?? Color.white;
        subtitle.text = line;
        seconds = Mathf.Max(seconds, VoiceOver.Speak(line) - 0.4f);
        for (float t = 0; t < 0.5f; t += Time.deltaTime) { subtitle.color = new Color(c.r, c.g, c.b, t / 0.5f); yield return null; }
        subtitle.color = c;
        yield return new WaitForSeconds(seconds);
        for (float t = 0; t < 0.6f; t += Time.deltaTime) { subtitle.color = new Color(c.r, c.g, c.b, 1f - t / 0.6f); yield return null; }
        subtitle.color = new Color(c.r, c.g, c.b, 0f);
    }

    public IEnumerator Title(string text, float seconds, Color color, float size = 52)
    {
        center.text = text; center.fontSize = size;
        seconds = Mathf.Max(seconds, VoiceOver.Speak(text) - 0.6f);
        for (float t = 0; t < 0.8f; t += Time.deltaTime) { center.color = new Color(color.r, color.g, color.b, t / 0.8f); yield return null; }
        yield return new WaitForSeconds(seconds);
        for (float t = 0; t < 0.8f; t += Time.deltaTime) { center.color = new Color(color.r, color.g, color.b, 1f - t / 0.8f); yield return null; }
        center.color = new Color(color.r, color.g, color.b, 0f);
    }

    // A phone-style notification card that pops in somewhere on screen.
    public void Card(string app, string message, System.Random rng)
    {
        RectTransform r = RuntimeUI.Rect("Card", cards);
        float x = (float)rng.NextDouble() * 1300f - 650f, y = (float)rng.NextDouble() * 640f - 300f;
        RuntimeUI.Place(r, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(560, 110));
        Image bg = r.gameObject.AddComponent<Image>(); bg.color = new Color(0.08f, 0.09f, 0.12f, 0.92f); bg.raycastTarget = false;
        Image bar = RuntimeUI.Box("Bar", r, new Color(0.85f, 0.25f, 0.3f, 1f));
        RuntimeUI.Stretch(bar.rectTransform, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(8, 0));
        TextMeshProUGUI a = RuntimeUI.Text("App", r, app.ToUpperInvariant(), 20, new Color(0.75f, 0.78f, 0.85f), TextAlignmentOptions.TopLeft);
        RuntimeUI.Stretch(a.rectTransform, Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-14, -12));
        TextMeshProUGUI m = RuntimeUI.Text("Msg", r, message, 28, Color.white, TextAlignmentOptions.BottomLeft);
        RuntimeUI.Stretch(m.rectTransform, Vector2.zero, Vector2.one, new Vector2(24, 12), new Vector2(-14, 0));
        r.localScale = Vector3.one * 0.6f;
        PopIn pop = r.gameObject.AddComponent<PopIn>();
        pop.Begin();
    }

    public void ClearCards()
    {
        for (int i = cards.childCount - 1; i >= 0; i--) Object.Destroy(cards.GetChild(i).gameObject);
    }
}
