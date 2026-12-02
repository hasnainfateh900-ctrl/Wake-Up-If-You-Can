using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

// Main menu.
// NEW: PLAY now opens a CHARACTER screen (Normal / Basic style, skin tone, outfit colour)
//      before the first dream starts. Choices are saved.
// NEW: HOW TO PLAY and SETTINGS now work. Before, they were plain text with no button.
//      They are turned into buttons automatically (objects named HowToPlayButton and
//      SettingsButton), so no scene changes are needed.
// FIXES (v3): menu resets time, audio and cursor; Play checks Build Settings; Quit works in editor.
public class MainMenuController : MonoBehaviour
{
    public string dreamSceneName = "Scene 1";
    public bool showCharacterSelect = true;

    static readonly Color Panel = new Color(0.04f, 0.05f, 0.07f, 0.94f);
    static readonly Color Accent = new Color(0.36f, 0.18f, 0.82f, 1f);
    static readonly Color Muted = new Color(0.22f, 0.24f, 0.30f, 1f);
    static readonly Color Gold = new Color(0.96f, 0.73f, 0.26f, 1f);

    private Canvas overlay;
    private GameObject characterPanel, howToPanel, settingsPanel;
    private Image previewHead, previewTorso, previewArmL, previewArmR, previewLegL, previewLegR;
    private readonly List<Button> styleButtons = new List<Button>();
    private readonly List<Button> skinButtons = new List<Button>();
    private readonly List<Button> outfitButtons = new List<Button>();
    private TextMeshProUGUI volumeText, sensitivityText;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        AudioListener.volume = CharacterSettings.Volume;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        overlay = RuntimeUI.CreateCanvas("MenuOverlay", 50);
        BuildCharacterPanel();
        BuildHowToPanel();
        BuildSettingsPanel();
        ShowOnly(null);

        MakeTextIntoButton("HowToPlayButton", () => ShowOnly(howToPanel));
        MakeTextIntoButton("SettingsButton", () => ShowOnly(settingsPanel));
    }

    // ---------------- buttons wired in the scene ----------------

    public void PlayGame()
    {
        if (showCharacterSelect && characterPanel != null && !characterPanel.activeSelf)
        {
            ShowOnly(characterPanel);
            return;
        }
        StartDream();
    }

    public void QuitGame()
    {
        Debug.Log("Quit button pressed");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void StartDream()
    {
        CharacterSettings.Save();
        if (Application.CanStreamedLevelBeLoaded(SceneNames.Resolve(dreamSceneName)))
            SceneManager.LoadScene(SceneNames.Resolve(dreamSceneName));
        else
            Debug.LogError("Scene '" + dreamSceneName + "' is not in File > Build Settings > Scenes In Build.");
    }

    void ShowOnly(GameObject panel)
    {
        if (characterPanel != null) characterPanel.SetActive(panel == characterPanel);
        if (howToPanel != null) howToPanel.SetActive(panel == howToPanel);
        if (settingsPanel != null) settingsPanel.SetActive(panel == settingsPanel);
    }

    void MakeTextIntoButton(string objectName, System.Action onClick)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) return;
        Button b = go.GetComponent<Button>();
        if (b == null) b = go.AddComponent<Button>();
        Graphic g = go.GetComponent<Graphic>();
        if (g != null) { b.targetGraphic = g; g.raycastTarget = true; }
        b.onClick.AddListener(() => { ProceduralSfx.Play2D("click", 0.6f); onClick(); });
    }

    // ---------------- character screen ----------------

    void BuildCharacterPanel()
    {
        Image bg = RuntimeUI.Box("Character", overlay.transform, Panel, true);
        RuntimeUI.Fill(bg.rectTransform);
        characterPanel = bg.gameObject;
        Transform t = bg.transform;

        TextMeshProUGUI title = RuntimeUI.Text("Title", t, "CHOOSE YOUR DREAMER", 64, Color.white, TextAlignmentOptions.Center);
        RuntimeUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1400, 90));

        // preview figure (left)
        RectTransform preview = RuntimeUI.Rect("Preview", t);
        RuntimeUI.Place(preview, new Vector2(0.5f, 0.5f), new Vector2(-470, 10), new Vector2(360, 620));
        RuntimeUI.Fill(RuntimeUI.Box("PreviewBg", preview, new Color(1f, 1f, 1f, 0.05f)).rectTransform);
        previewLegL = PreviewPart(preview, new Vector2(-38, -170), new Vector2(60, 230));
        previewLegR = PreviewPart(preview, new Vector2(38, -170), new Vector2(60, 230));
        previewTorso = PreviewPart(preview, new Vector2(0, 50), new Vector2(170, 230));
        previewArmL = PreviewPart(preview, new Vector2(-112, 50), new Vector2(44, 210));
        previewArmR = PreviewPart(preview, new Vector2(112, 50), new Vector2(44, 210));
        previewHead = PreviewPart(preview, new Vector2(0, 230), new Vector2(110, 110));

        // options (right)
        float x = 230, y = 250;
        OptionLabel(t, "Style", x, y);
        for (int i = 0; i < CharacterSettings.StyleNames.Length; i++)
        {
            int idx = i;
            Button b = RuntimeUI.Button(CharacterSettings.StyleNames[i], t, Muted, () => { CharacterSettings.Style = idx; Refresh(); }, 32);
            RuntimeUI.Place(b.transform as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(x + 110 + i * 240, y - 70), new Vector2(220, 70));
            styleButtons.Add(b);
        }

        y -= 190;
        OptionLabel(t, "Skin tone", x, y);
        for (int i = 0; i < CharacterSettings.SkinTones.Length; i++)
        {
            int idx = i;
            Button b = RuntimeUI.Button("", t, CharacterSettings.SkinTones[i], () => { CharacterSettings.Skin = idx; Refresh(); });
            RuntimeUI.Place(b.transform as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(x + 50 + i * 120, y - 70), new Vector2(90, 90));
            skinButtons.Add(b);
        }

        y -= 200;
        OptionLabel(t, "Outfit colour", x, y);
        for (int i = 0; i < CharacterSettings.OutfitColors.Length; i++)
        {
            int idx = i;
            Button b = RuntimeUI.Button("", t, CharacterSettings.OutfitColors[i], () => { CharacterSettings.Outfit = idx; Refresh(); });
            RuntimeUI.Place(b.transform as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(x + 50 + i * 120, y - 70), new Vector2(90, 90));
            outfitButtons.Add(b);
        }

        Button back = RuntimeUI.Button("BACK", t, Muted, () => ShowOnly(null), 34);
        RuntimeUI.Place(back.transform as RectTransform, new Vector2(0.5f, 0f), new Vector2(-200, 80), new Vector2(320, 84));
        Button start = RuntimeUI.Button("START DREAM", t, Accent, StartDream, 34);
        RuntimeUI.Place(start.transform as RectTransform, new Vector2(0.5f, 0f), new Vector2(200, 80), new Vector2(380, 84));

        Refresh();
    }

    Image PreviewPart(RectTransform parent, Vector2 pos, Vector2 size)
    {
        Image img = RuntimeUI.Box("Part", parent, Color.white);
        RuntimeUI.Place(img.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
        return img;
    }

    void OptionLabel(Transform parent, string text, float x, float y)
    {
        TextMeshProUGUI l = RuntimeUI.Text(text, parent, text.ToUpper(), 32, Gold, TextAlignmentOptions.Left);
        RuntimeUI.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x + 300, y), new Vector2(700, 50));
    }

    void Refresh()
    {
        Color skin = CharacterSettings.SkinTones[CharacterSettings.Skin];
        Color outfit = CharacterSettings.OutfitColors[CharacterSettings.Outfit];
        bool basic = CharacterSettings.Style == CharacterSettings.StyleBasic;

        previewHead.color = basic ? outfit : skin;
        previewTorso.color = outfit;
        previewArmL.color = outfit;
        previewArmR.color = outfit;
        previewLegL.color = basic ? outfit : CharacterSettings.TrouserColor;
        previewLegR.color = previewLegL.color;

        Highlight(styleButtons, CharacterSettings.Style, true);
        Highlight(skinButtons, CharacterSettings.Skin, false);
        Highlight(outfitButtons, CharacterSettings.Outfit, false);
    }

    void Highlight(List<Button> buttons, int selected, bool recolour)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            bool on = i == selected;
            buttons[i].transform.localScale = on ? Vector3.one * 1.15f : Vector3.one;
            if (recolour)
            {
                Image img = buttons[i].targetGraphic as Image;
                if (img != null) img.color = on ? Accent : Muted;
            }
        }
    }

    // ---------------- how to play ----------------

    void BuildHowToPanel()
    {
        Image bg = RuntimeUI.Box("HowToPlay", overlay.transform, Panel, true);
        RuntimeUI.Fill(bg.rectTransform);
        howToPanel = bg.gameObject;

        TextMeshProUGUI title = RuntimeUI.Text("Title", bg.transform, "HOW TO PLAY", 64, Color.white, TextAlignmentOptions.Center);
        RuntimeUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1200, 90));

        string body =
            "<b><color=#F5B942>The story</color></b>\n" +
            "Crushed by pressure he carried alone, he fell into a deep sleep. Now he is trapped in his own dreams, " +
            "and something in the fog does not want him to wake up.\n\n" +
            "<b><color=#F5B942>Goal</color></b>\n" +
            "In each dream, walk into the glowing memories to let them go, then find the light. Three dreams stand between you and waking up.\n\n" +
            "<b><color=#F5B942>Danger</color></b>\n" +
            "Keepers hunt you. Being near one raises your <b>FEAR</b>. Sprinting uses <b>STAMINA</b> - run early, while it is still far. " +
            "When one gets close, strike it with your <b>LIGHT</b> to stun it (1 strike in Dream 1, 2 in Dream 2, 3 in Dream 3). " +
            "If fear fills up or health runs out, the dream restarts.\n\n" +
            "<b><color=#F5B942>Controls</color></b>\n" +
            "WASD move  ·  Shift sprint  ·  Space jump  ·  Mouse look  ·  F / click strike  ·  Esc pause";
        TextMeshProUGUI t = RuntimeUI.Text("Body", bg.transform, body, 34, Color.white, TextAlignmentOptions.TopLeft);
        RuntimeUI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1300, 700));

        Button back = RuntimeUI.Button("BACK", bg.transform, Accent, () => ShowOnly(null), 34);
        RuntimeUI.Place(back.transform as RectTransform, new Vector2(0.5f, 0f), new Vector2(0, 80), new Vector2(320, 84));
    }

    // ---------------- settings ----------------

    void BuildSettingsPanel()
    {
        Image bg = RuntimeUI.Box("Settings", overlay.transform, Panel, true);
        RuntimeUI.Fill(bg.rectTransform);
        settingsPanel = bg.gameObject;
        Transform t = bg.transform;

        TextMeshProUGUI title = RuntimeUI.Text("Title", t, "SETTINGS", 64, Color.white, TextAlignmentOptions.Center);
        RuntimeUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1200, 90));

        volumeText = SettingRow(t, "Volume", 120,
            () => { CharacterSettings.Volume -= 0.1f; RefreshSettings(); },
            () => { CharacterSettings.Volume += 0.1f; RefreshSettings(); });
        sensitivityText = SettingRow(t, "Mouse sensitivity", -40,
            () => { CharacterSettings.Sensitivity -= 0.02f; RefreshSettings(); },
            () => { CharacterSettings.Sensitivity += 0.02f; RefreshSettings(); });

        Button back = RuntimeUI.Button("BACK", t, Accent, () => { CharacterSettings.Save(); ShowOnly(null); }, 34);
        RuntimeUI.Place(back.transform as RectTransform, new Vector2(0.5f, 0f), new Vector2(0, 80), new Vector2(320, 84));
        RefreshSettings();
    }

    TextMeshProUGUI SettingRow(Transform parent, string label, float y, System.Action minus, System.Action plus)
    {
        TextMeshProUGUI l = RuntimeUI.Text(label, parent, label.ToUpper(), 36, Gold, TextAlignmentOptions.Right);
        RuntimeUI.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-260, y), new Vector2(560, 70));
        Button m = RuntimeUI.Button("-", parent, Muted, minus, 44);
        RuntimeUI.Place(m.transform as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(80, y), new Vector2(80, 70));
        TextMeshProUGUI v = RuntimeUI.Text("Value", parent, "", 38, Color.white, TextAlignmentOptions.Center);
        RuntimeUI.Place(v.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(220, y), new Vector2(180, 70));
        Button p = RuntimeUI.Button("+", parent, Muted, plus, 44);
        RuntimeUI.Place(p.transform as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(360, y), new Vector2(80, 70));
        return v;
    }

    void RefreshSettings()
    {
        volumeText.text = Mathf.RoundToInt(CharacterSettings.Volume * 100f) + "%";
        sensitivityText.text = CharacterSettings.Sensitivity.ToString("0.00");
    }
}
