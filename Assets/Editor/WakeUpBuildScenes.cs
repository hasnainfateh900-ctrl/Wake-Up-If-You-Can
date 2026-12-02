#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

// NEW (editor only). Puts MainMenu, Scene 1, Scene 2 and Scene 3 into
// File > Build Settings in the right order, automatically when Unity loads, so the
// Play button and the dream doors can always load the next scene.
// It finds the scenes in ANY folder (Assets/Scenes, Assets/, a subfolder...) and accepts
// "Scene 1" or "Scene_1". Run it by hand from: Wake Up > Add Dream Scenes To Build Settings.
[InitializeOnLoad]
public static class WakeUpBuildScenes
{
    static readonly string[][] Wanted =
    {
        new[] { "MainMenu", "Main Menu", "Main_Menu" },
        new[] { "Prologue" },                       // optional (standalone opening cutscene)
        new[] { "Scene 1", "Scene_1", "Scene1" },
        new[] { "Scene 2", "Scene_2", "Scene2" },
        new[] { "Scene 3", "Scene_3", "Scene3" },
        new[] { "WakeUp" }                          // optional (standalone real-world ending)
    };
    static readonly string[] Optional = { "Prologue", "WakeUp" };

    static WakeUpBuildScenes()
    {
        EditorApplication.delayCall += () => AddScenes(false);
    }

    [MenuItem("Wake Up/Add Dream Scenes To Build Settings")]
    static void AddScenesFromMenu() { AddScenes(true); }

    public static void AddScenes(bool report)
    {
        List<string> allScenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).ToList();

        var ordered = new List<string>();
        var missing = new List<string>();
        foreach (string[] names in Wanted)
        {
            string found = allScenes.FirstOrDefault(p => names.Any(n =>
                string.Equals(System.IO.Path.GetFileNameWithoutExtension(p), n, System.StringComparison.OrdinalIgnoreCase)));
            if (found != null) ordered.Add(found); else if (!Optional.Contains(names[0])) missing.Add(names[0]);
        }

        var current = EditorBuildSettings.scenes.ToList();
        var result = ordered.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
        foreach (var s in current)
            if (!result.Any(r => r.path == s.path))
                result.Add(s);

        bool changed = result.Count != current.Count;
        for (int i = 0; !changed && i < result.Count; i++)
            changed = result[i].path != current[i].path || result[i].enabled != current[i].enabled;

        if (changed)
        {
            EditorBuildSettings.scenes = result.ToArray();
            UnityEngine.Debug.Log("Wake Up: scenes in Build Settings -> " + string.Join(", ", ordered));
        }
        if (missing.Count > 0)
            UnityEngine.Debug.LogWarning("Wake Up: could not find these scenes in Assets: " + string.Join(", ", missing));
        else if (report && !changed)
            UnityEngine.Debug.Log("Wake Up: Build Settings already correct.");
    }
}
#endif
