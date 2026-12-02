using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// NEW. Background music for every scene, with no setup needed. It starts by itself when
// the game runs and picks a loop from Assets/Resources/WakeUpAudio by scene name:
//   MainMenu -> ambient_menu,  Scene 1 -> ambient_sadness,
//   Scene 2  -> ambient_fear,  Scene 3 -> ambient_denial
// If a scene already plays its own looping music, this stays quiet so nothing doubles up.
// Volume follows the Settings slider (AudioListener.volume) and pauses with the game.
public class DreamAmbience : MonoBehaviour
{
    public static DreamAmbience Instance { get; private set; }

    [Range(0f, 1f)] public float musicVolume = 0.35f;
    public float crossfadeSeconds = 1.5f;

    AudioSource source;
    string currentClip = "";
    Coroutine fade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("DreamAmbience");
        DontDestroyOnLoad(go);
        go.AddComponent<DreamAmbience>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    bool overrideActive;

    // v13: play a special track (e.g. the boss-fight metal) until StopOverride is called.
    public static void PlayOverride(string clipName, float volume = 0.6f)
    {
        if (Instance == null) return;
        AudioClip clip = Resources.Load<AudioClip>("WakeUpAudio/" + clipName);
        if (clip == null) return;
        Instance.overrideActive = true;
        Instance.currentClip = clipName;
        if (Instance.fade != null) Instance.StopCoroutine(Instance.fade);
        Instance.fade = Instance.StartCoroutine(Instance.SwapTo(clip, volume, 0.6f));
    }

    public static void StopOverride(float seconds = 2.5f)
    {
        if (Instance == null || !Instance.overrideActive) return;
        Instance.overrideActive = false;
        Instance.currentClip = "";
        Instance.FadeTo(0f, seconds);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        overrideActive = false;
        string clipName = ClipFor(scene.name);
        if (clipName == null || SceneHasOwnMusic())
        {
            FadeTo(0f, crossfadeSeconds);
            currentClip = "";
            return;
        }
        if (clipName == currentClip && source.isPlaying) return;

        AudioClip clip = Resources.Load<AudioClip>("WakeUpAudio/" + clipName);
        if (clip == null) return;
        currentClip = clipName;
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(SwapTo(clip));
    }

    static string ClipFor(string sceneName)
    {
        string n = sceneName.Replace("_", " ").ToLowerInvariant();
        if (n.Contains("menu")) return "ambient_menu";
        if (n.EndsWith("1")) return "ambient_sadness";
        if (n.EndsWith("2")) return "ambient_fear";
        if (n.EndsWith("3")) return "ambient_denial";
        return null;
    }

    bool SceneHasOwnMusic()
    {
        foreach (AudioSource a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a != source && a.loop && (a.isPlaying || a.playOnAwake) && a.clip != null && a.clip.length > 12f && a.GetComponent<ChaseFX>() == null)
                return true;
        return false;
    }

    IEnumerator SwapTo(AudioClip clip) { return SwapTo(clip, musicVolume, crossfadeSeconds); }

    IEnumerator SwapTo(AudioClip clip, float volume, float seconds)
    {
        if (source.isPlaying) yield return Fade(0f, seconds * 0.5f);
        source.clip = clip;
        source.Play();
        yield return Fade(volume, seconds);
    }

    void FadeTo(float target, float seconds)
    {
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Fade(target, seconds));
    }

    IEnumerator Fade(float target, float seconds)
    {
        float start = source.volume;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(start, target, t / Mathf.Max(0.01f, seconds));
            yield return null;
        }
        source.volume = target;
        if (target <= 0f) source.Stop();
    }

    // Used by the endings so the music fades under the final moment.
    public static void FadeOutMusic(float seconds)
    {
        if (Instance != null) { Instance.currentClip = ""; Instance.FadeTo(0f, seconds); }
    }
}
