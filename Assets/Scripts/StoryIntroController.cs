using UnityEngine;
using TMPro;
using System.Collections;

// Opening monologue on a black screen, then fade into the forest.
// FIXES:
//  - The Keeper chased (and could attack) the player during the intro while the player
//    was frozen on a black screen. KeeperChase and KeeperAttack are now paused until the
//    forest is revealed (found automatically; extra scripts can go in Disable During Intro).
//  - Crashed (NullReferenceException) if Black Screen or Story Text was left empty.
//  - After the fade the black screen can never catch mouse clicks.
//  - Press Space / Enter / click to skip the intro (handy for testing and playtests).
//  - Intro lines are now editable per scene (Intro Lines), so each dream has its own monologue.
//  - Only scripts that were ON before the intro are switched back on afterwards
//    (so the Keeper stays harmless in Dream 3).
public class StoryIntroController : MonoBehaviour
{
    [Header("UI References")]
    public CanvasGroup blackScreen;
    public TMP_Text storyText;
    public GameObject playerHealthBar;

    [Header("Player")]
    public Behaviour playerMovement;
    public GameObject objectiveText;

    [Header("Paused During Intro")]
    public Behaviour[] disableDuringIntro;   // optional extra scripts

    [Header("Monologue")]
    public string dreamTitle = "";        // e.g. "DREAM I  ·  SADNESS", shown first
    public string[] introLines =
    {
        "Where... am I?",
        "Why does this place feel so familiar?",
        "I need to find a way out...",
        "Wait... who's there?"
    };

    [Header("Timing")]
    public float fadeSpeed = 1f;
    public float textDisplayTime = 2.5f;
    public float pauseBetweenLines = 0.5f;
    public bool allowSkip = true;

    private KeeperAttack[] keeperAttacks;
    private KeeperChase[] keeperChases;
    private readonly System.Collections.Generic.List<Behaviour> pausedByIntro = new System.Collections.Generic.List<Behaviour>();
    private bool skipRequested;

    void Start()
    {
        if (blackScreen != null)
        {
            blackScreen.alpha = 1f;
            blackScreen.blocksRaycasts = false;
        }
        if (storyText != null)
            storyText.alpha = 0f;

        if (playerHealthBar != null) playerHealthBar.SetActive(false);
        if (playerMovement != null) playerMovement.enabled = false;
        if (objectiveText != null) objectiveText.SetActive(false);

        SetIntroBlockers(false);

        StartCoroutine(PlayIntroduction());
    }

    void Update()
    {
        if (!allowSkip || skipRequested) return;

        var kb = UnityEngine.InputSystem.Keyboard.current;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) ||
            (mouse != null && mouse.leftButton.wasPressedThisFrame))
        {
            skipRequested = true;
        }
    }

    IEnumerator PlayIntroduction()
    {
        string[] lines = introLines ?? new string[0];

        if (!string.IsNullOrEmpty(dreamTitle) && !skipRequested)
            yield return ShowLine(dreamTitle);

        foreach (string line in lines)
        {
            if (skipRequested) break;
            yield return ShowLine(line);
        }

        if (storyText != null) storyText.alpha = 0f;

        // Reveal the forest.
        yield return FadeBlack(blackScreen != null ? blackScreen.alpha : 1f, 0f);

        if (blackScreen != null)
        {
            blackScreen.blocksRaycasts = false;
            blackScreen.interactable = false;
        }

        if (objectiveText != null) objectiveText.SetActive(true);
        if (playerHealthBar != null) playerHealthBar.SetActive(true);
        if (playerMovement != null) playerMovement.enabled = true;

        SetIntroBlockers(true);
    }

    void SetIntroBlockers(bool enabledState)
    {
        if (!enabledState)
        {
            pausedByIntro.Clear();
            var all = new System.Collections.Generic.List<Behaviour>();
            if (disableDuringIntro != null) all.AddRange(disableDuringIntro);
            if (keeperAttacks == null) keeperAttacks = FindObjectsByType<KeeperAttack>(FindObjectsSortMode.None);
            if (keeperChases == null) keeperChases = FindObjectsByType<KeeperChase>(FindObjectsSortMode.None);
            all.AddRange(keeperAttacks);
            all.AddRange(keeperChases);
            foreach (Behaviour b in all)
            {
                if (b != null && b.enabled)
                {
                    b.enabled = false;
                    pausedByIntro.Add(b);
                }
            }
        }
        else
        {
            foreach (Behaviour b in pausedByIntro)
                if (b != null) b.enabled = true;
            pausedByIntro.Clear();
        }
    }

    IEnumerator ShowLine(string message)
    {
        if (storyText == null) yield break;

        storyText.text = message;
        float voice = VoiceOver.Speak(message);
        yield return FadeText(0f, 1f);

        float t = 0f;
        float hold = Mathf.Max(textDisplayTime, voice - 0.6f);
        while (t < hold && !skipRequested) { t += Time.deltaTime; yield return null; }

        yield return FadeText(storyText.alpha, 0f);

        t = 0f;
        while (t < pauseBetweenLines && !skipRequested) { t += Time.deltaTime; yield return null; }
    }

    IEnumerator FadeText(float start, float end)
    {
        if (storyText == null) yield break;

        float time = 0f;
        storyText.alpha = start;

        while (time < 1f)
        {
            time += Time.deltaTime * fadeSpeed * (skipRequested ? 4f : 1f);
            storyText.alpha = Mathf.Lerp(start, end, time);
            yield return null;
        }
        storyText.alpha = end;
    }

    IEnumerator FadeBlack(float start, float end)
    {
        if (blackScreen == null) yield break;

        float time = 0f;
        blackScreen.alpha = start;

        while (time < 1f)
        {
            time += Time.deltaTime * fadeSpeed;
            blackScreen.alpha = Mathf.Lerp(start, end, time);
            yield return null;
        }
        blackScreen.alpha = end;
    }
}
