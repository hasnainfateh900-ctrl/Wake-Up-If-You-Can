using UnityEngine;

// NEW. The player's chosen look and game settings, saved between sessions (PlayerPrefs).
public static class CharacterSettings
{
    public const int StyleNormal = 0;   // shirt + trousers
    public const int StyleBasic = 1;    // plain, one colour (mannequin look)

    public static readonly string[] StyleNames = { "Normal", "Basic" };

    public static readonly Color[] SkinTones =
    {
        new Color(1.00f, 0.86f, 0.74f, 1f),
        new Color(0.87f, 0.67f, 0.50f, 1f),
        new Color(0.65f, 0.45f, 0.30f, 1f),
        new Color(0.42f, 0.28f, 0.18f, 1f)
    };

    public static readonly Color[] OutfitColors =
    {
        new Color(0.20f, 0.22f, 0.26f, 1f),  // charcoal
        new Color(0.15f, 0.20f, 0.42f, 1f),  // navy
        new Color(0.45f, 0.12f, 0.15f, 1f),  // maroon
        new Color(0.15f, 0.35f, 0.22f, 1f),  // forest
        new Color(0.75f, 0.60f, 0.20f, 1f),  // mustard
        new Color(0.80f, 0.80f, 0.82f, 1f)   // light grey
    };

    public static readonly Color TrouserColor = new Color(0.12f, 0.14f, 0.20f, 1f);

    public static int Style
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("WU_Style", StyleNormal), 0, StyleNames.Length - 1); }
        set { PlayerPrefs.SetInt("WU_Style", value); }
    }

    public static int Skin
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("WU_Skin", 1), 0, SkinTones.Length - 1); }
        set { PlayerPrefs.SetInt("WU_Skin", value); }
    }

    public static int Outfit
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("WU_Outfit", 0), 0, OutfitColors.Length - 1); }
        set { PlayerPrefs.SetInt("WU_Outfit", value); }
    }

    public static float Volume
    {
        get { return Mathf.Clamp01(PlayerPrefs.GetFloat("WU_Volume", 1f)); }
        set { PlayerPrefs.SetFloat("WU_Volume", Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
    }

    public static float Sensitivity
    {
        get { return Mathf.Clamp(PlayerPrefs.GetFloat("WU_Sensitivity", 0.12f), 0.02f, 0.5f); }
        set { PlayerPrefs.SetFloat("WU_Sensitivity", Mathf.Clamp(value, 0.02f, 0.5f)); }
    }

    public static void Save() { PlayerPrefs.Save(); }
}
