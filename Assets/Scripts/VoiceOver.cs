using UnityEngine;

// NEW (v13). Voice acting. Every spoken line has a voice clip in
// Assets/Resources/WakeUpVoice, named from the line's text (v_xxxxxxxx.wav).
// Subtitles, the dream intros, the Keeper's dialogue, your answers and the whispers all call
// Speak(text); if a clip exists it plays, otherwise the line just stays silent.
// To replace a voice with your own recording, record the same line and save it over the
// matching file (the Console logs the file name of each line when "logLines" is on).
public static class VoiceOver
{
    public static bool logLines = false;
    public static float volume = 1f;
    static AudioSource source;

    // Plays the line; returns its length in seconds (0 if there is no recording).
    public static float Speak(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        string key = Key(text);
        if (logLines) Debug.Log("Voice line '" + text + "' -> Resources/WakeUpVoice/" + key + ".wav");
        AudioClip clip = Resources.Load<AudioClip>("WakeUpVoice/" + key);
        if (clip == null) return 0f;
        if (source == null)
        {
            GameObject go = new GameObject("VoiceOver");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            source.ignoreListenerPause = true;   // keeps talking over a paused/frozen scene
        }
        source.Stop();
        source.clip = clip;
        source.volume = volume;
        source.Play();
        return clip.length;
    }

    public static void Stop() { if (source != null) source.Stop(); }

    public static bool IsSpeaking { get { return source != null && source.isPlaying; } }

    // Same rule as the tool that made the clips: lowercase letters and digits only, FNV-1a hash.
    public static string Key(string text)
    {
        uint h = 2166136261;
        foreach (char raw in text.ToLowerInvariant())
        {
            if (raw >= 128 || !char.IsLetterOrDigit(raw)) continue;
            h ^= (byte)raw;
            h *= 16777619;
        }
        return "v_" + h.ToString("x8");
    }
}
