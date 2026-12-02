using UnityEngine;
using System.Collections.Generic;

// NEW. Plays the game's sound effects. It first loads the real sound file from
// Assets/Resources/WakeUpAudio/<name>.wav; if that file is missing it generates a
// stand-in in code (whoosh, hit, chime, sting), so the game is never silent.
public static class ProceduralSfx
{
    const int Rate = 44100;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static void Play(string name, Vector3 position, float volume = 1f)
    {
        AudioClip clip = Get(name);
        if (clip != null) AudioSource.PlayClipAtPoint(clip, position, volume);
    }

    public static void Play2D(string name, float volume = 1f)
    {
        Camera cam = Camera.main;
        Play(name, cam != null ? cam.transform.position : Vector3.zero, volume);
    }

    public static AudioClip Get(string name)
    {
        AudioClip clip;
        if (cache.TryGetValue(name, out clip) && clip != null) return clip;

        // Real sound files win: Assets/Resources/WakeUpAudio/<name>.wav
        clip = Resources.Load<AudioClip>("WakeUpAudio/" + name);
        if (clip != null) { cache[name] = clip; return clip; }

        float[] data;
        switch (name)
        {
            case "whoosh": data = Whoosh(0.55f); break;
            case "hit": data = Hit(0.45f); break;
            case "chime": data = Chime(1.6f); break;
            case "sting": data = Sting(1.4f); break;
            default: return null;
        }
        clip = AudioClip.Create("sfx_" + name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        cache[name] = clip;
        return clip;
    }

    static float[] Whoosh(float seconds)
    {
        int n = (int)(seconds * Rate);
        float[] d = new float[n];
        System.Random rng = new System.Random(7);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float env = Mathf.Sin(t * Mathf.PI);           // swell in and out
            float cutoff = Mathf.Lerp(0.02f, 0.25f, t);    // brighter as it passes
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += cutoff * (noise - lp);
            d[i] = lp * env * 0.9f;
        }
        return d;
    }

    static float[] Hit(float seconds)
    {
        int n = (int)(seconds * Rate);
        float[] d = new float[n];
        System.Random rng = new System.Random(3);
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Rate;
            float freq = Mathf.Lerp(120f, 45f, t / seconds);
            phase += 2f * Mathf.PI * freq / Rate;
            float body = Mathf.Sin(phase) * Mathf.Exp(-t * 9f);
            float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 60f) * 0.4f;
            d[i] = (body + click) * 0.9f;
        }
        return d;
    }

    static float[] Chime(float seconds)
    {
        int n = (int)(seconds * Rate);
        float[] d = new float[n];
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int k = 0; k < notes.Length; k++)
        {
            int start = (int)(k * 0.12f * Rate);
            for (int i = start; i < n; i++)
            {
                float t = (float)(i - start) / Rate;
                d[i] += Mathf.Sin(2f * Mathf.PI * notes[k] * t) * Mathf.Exp(-t * 3f) * 0.18f;
            }
        }
        return d;
    }

    static float[] Sting(float seconds)
    {
        int n = (int)(seconds * Rate);
        float[] d = new float[n];
        float[] freqs = { 55f, 58.3f, 82.4f, 87.3f };
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Rate;
            float env = Mathf.Min(1f, t * 3f) * Mathf.Exp(-t * 1.6f);
            float s = 0f;
            foreach (float f in freqs) s += Mathf.Sin(2f * Mathf.PI * f * t);
            d[i] = s * 0.2f * env;
        }
        return d;
    }
}
