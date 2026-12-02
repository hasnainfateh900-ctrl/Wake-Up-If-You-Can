using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// STANDALONE. Put this in an empty "MainMenu" scene and press Play. It builds a misty forest
// background with a slowly drifting camera, the title, and the original menu layout:
// PLAY / SETTINGS / HOW TO PLAY / QUIT as plain text buttons in the middle of the screen.
// MainMenuController then adds the character, settings and how-to-play screens.
public class MenuWorld : MonoBehaviour
{
    void Awake()
    {
        Time.timeScale = 1f;
        DreamTheme th = DreamTheme.For(DreamKind.Sadness);
        th.fogDensity = 0.04f;
        th.bushCount = 1200;

        // A path through the trees, straight ahead of the camera
        var clear = new List<Vector3>();
        for (float z = -50f; z <= 10f; z += 5f) clear.Add(new Vector3(Mathf.Sin(z * 0.08f) * 2f, z, 4.5f));

        WakeUpArt art = WakeUpArt.Get();
        bool picture = art != null && art.menuBackground != null;   // your menu picture (Art Slots)

        Transform env = new GameObject("MenuForest").transform;
        ForestBuilder.ApplyLighting(th, env);
        if (!picture) ForestBuilder.Build(th, env, 4242, clear);

        // A few memory crystals glowing down the path
        Material crystal = Look.Glow(th.crystal, 2.4f);
        Vector2[] spots = { new Vector2(-4f, -8f), new Vector2(5f, 2f), new Vector2(-2f, 14f) };
        foreach (Vector2 s in picture ? new Vector2[0] : spots)
        {
            Vector3 p = ForestBuilder.Ground(s.x, s.y) + Vector3.up * 0.9f;
            Transform cl = new GameObject("Crystal").transform;
            cl.SetParent(env, false);
            cl.position = p;
            for (int i = 0; i < 5; i++)
                Look.Solid("Shard", cl, Look.Crystal(), crystal, Vector3.down * 0.4f,
                    i == 0 ? Quaternion.identity : Quaternion.Euler(25f, i * 90f, 0), Vector3.one * (i == 0 ? 1.5f : 1f));
            cl.gameObject.AddComponent<Bob>();
            Light l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(cl, false);
            l.type = LightType.Point; l.color = th.crystal; l.range = 7f; l.intensity = 2f;
        }

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = th.fog;
        cam.farClipPlane = 220f;
        camGo.AddComponent<AudioListener>();
        if (!picture)
        {
            camGo.AddComponent<MenuCameraDrift>();
            ForestBuilder.Particles("leaves", camGo.transform.parent, Color.white);
        }
        else cam.backgroundColor = Color.black;

        DreamWorld.EnsureEventSystem(null);
        BuildMenuUI(picture ? art.menuBackground : null);

        MainMenuController controller = gameObject.AddComponent<MainMenuController>();
        controller.dreamSceneName = Application.CanStreamedLevelBeLoaded("Prologue") ? "Prologue" : "Scene 1";   // opening cutscene first
        Wire("PlayButton", controller.PlayGame);
        Wire("QuitButton", controller.QuitGame);
    }

    static void BuildMenuUI(Texture2D background)
    {
        Canvas c = RuntimeUI.CreateCanvas("MenuCanvas", 0);

        if (background != null)
        {
            // Fills the screen without stretching (crops the edges if needed), like the original menu
            RectTransform bg = RuntimeUI.Rect("Background", c.transform);
            RuntimeUI.Fill(bg);
            RawImage img = bg.gameObject.AddComponent<RawImage>();
            img.texture = background;
            img.raycastTarget = false;
            AspectRatioFitter fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = background.width / (float)Mathf.Max(1, background.height);
        }

        Image tint = RuntimeUI.Box("Darken", c.transform, new Color(0.03f, 0.06f, 0.06f, 0.35f));
        RuntimeUI.Fill(tint.rectTransform);
        Image vig = RuntimeUI.Box("Vignette", c.transform, Color.white);
        vig.sprite = Look.VignetteSprite();
        RuntimeUI.Fill(vig.rectTransform);

        TextMeshProUGUI title = RuntimeUI.Text("Title", c.transform, "WAKE UP IF YOU CAN", 104, new Color(0.95f, 0.97f, 0.95f, 0.95f), TextAlignmentOptions.Center);
        title.characterSpacing = 12f;
        title.fontStyle = FontStyles.Bold;
        RuntimeUI.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 280), new Vector2(1700, 150));
        TextMeshProUGUI sub = RuntimeUI.Text("Subtitle", c.transform, "a dream you have to survive", 34, new Color(0.85f, 0.9f, 0.88f, 0.8f), TextAlignmentOptions.Center);
        sub.fontStyle = FontStyles.Italic;
        RuntimeUI.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(1200, 60));

        TextButton("PlayButton", c.transform, "PLAY", new Vector2(0, 30));
        TextButton("SettingsButton", c.transform, "SETTINGS", new Vector2(0, -60));
        TextButton("HowToPlayButton", c.transform, "HOW TO PLAY", new Vector2(0, -150));
        TextButton("QuitButton", c.transform, "QUIT", new Vector2(0, -240));

        TextMeshProUGUI credits = RuntimeUI.Text("Credits", c.transform, "Hasnain · Mani · Carlos · Sazid   —   University of New Haven", 24, new Color(0.85f, 0.9f, 0.88f, 0.7f), TextAlignmentOptions.Center);
        RuntimeUI.Place(credits.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1400, 40));
    }

    // Plain white text that lights up gold when you point at it (like the original menu).
    static void TextButton(string name, Transform parent, string text, Vector2 pos)
    {
        TextMeshProUGUI t = RuntimeUI.Text(name, parent, text, 50, Color.white, TextAlignmentOptions.Center);
        t.raycastTarget = true;
        t.characterSpacing = 4f;
        RuntimeUI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), pos, new Vector2(520, 80));
        Button b = t.gameObject.AddComponent<Button>();
        b.targetGraphic = t;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.85f, 0.45f);
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.75f, 0.7f, 0.6f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
    }

    static void Wire(string name, UnityEngine.Events.UnityAction action)
    {
        GameObject go = GameObject.Find(name);
        if (go == null) return;
        Button b = go.GetComponent<Button>();
        b.onClick.AddListener(() => ProceduralSfx.Play2D("click", 0.6f));
        b.onClick.AddListener(action);
    }
}
