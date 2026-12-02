#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// STANDALONE (editor only). One click sets up the whole game in a NEW, EMPTY project:
//   Wake Up > Build Standalone Game
// It imports the TextMeshPro fonts if missing, creates MainMenu, Scene 1, Scene 2 and
// Scene 3 in Assets/Scenes (each holds one object that builds the dream in code),
// puts them in Build Settings and opens MainMenu. Then just press Play.
// The first time the project opens with this script, it offers to do this for you.
[InitializeOnLoad]
public static class WakeUpStandaloneSetup
{
    const string Dir = "Assets/Scenes";
    const string AskedKey = "WakeUpStandaloneAsked";

    static WakeUpStandaloneSetup()
    {
        EditorApplication.delayCall += AutoOffer;
    }

    static void AutoOffer()
    {
        if (SessionState.GetBool(AskedKey, false)) return;
        SessionState.SetBool(AskedKey, true);
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        if (AlreadyBuilt())
        {
            EnsureTmpEssentials();
            return;
        }
        // Your original scenes are here (e.g. you copied the original Assets folder in):
        // never offer to replace them. The menu item still works if you really want to.
        if (AssetDatabase.FindAssets("t:Scene").Select(AssetDatabase.GUIDToAssetPath)
            .Any(p => { string n = Path.GetFileNameWithoutExtension(p).Replace("_", " "); return n == "Scene 1" || n == "MainMenu"; }))
        {
            Debug.Log("Wake Up: your own scenes were found, so the standalone build was not offered. (Menu: Wake Up > Build Standalone Game replaces them.)");
            return;
        }
        if (EditorUtility.DisplayDialog("Wake Up If You Can",
            "Build the standalone game now?\n\nThis creates (or replaces) MainMenu, Prologue, Scene 1, Scene 2, Scene 3 and WakeUp in Assets/Scenes. " +
            "The forest, crystals, Keeper and menus are all built in code, so no other art is needed.\n\n" +
            "You can also do it later from the menu: Wake Up > Build Standalone Game.",
            "Build it", "Not now"))
            Build();
    }

    [MenuItem("Wake Up/Build Standalone Game", priority = 0)]
    public static void Build()
    {
        if (File.Exists(Dir + "/Scene 1.unity") && !AlreadyBuilt() &&
            !EditorUtility.DisplayDialog("Wake Up If You Can", "This REPLACES your MainMenu, Scene 1, Scene 2 and Scene 3 with the code-built versions. Continue?", "Replace them", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureTmpEssentials();
        Directory.CreateDirectory(Dir);

        MakeScene("MainMenu", go => go.AddComponent<MenuWorld>());
        MakeScene("Scene 1", go => go.AddComponent<DreamWorld>().dream = DreamKind.Sadness);
        MakeScene("Scene 2", go => go.AddComponent<DreamWorld>().dream = DreamKind.Fear);
        MakeScene("Scene 3", go => go.AddComponent<DreamWorld>().dream = DreamKind.Denial);
        MakeScene("Prologue", go => go.AddComponent<PrologueWorld>());
        MakeScene("WakeUp", go => go.AddComponent<WakeUpRoom>());
        AssetDatabase.Refresh();

        WakeUpBuildScenes.AddScenes(true);
        EditorSceneManager.OpenScene(Dir + "/MainMenu.unity");
        Debug.Log("Wake Up: standalone game ready. MainMenu is open - press Play.");
        EditorUtility.DisplayDialog("Wake Up If You Can", "Done! MainMenu is open.\n\nPress the Play button at the top of Unity.", "OK");
    }

    static void MakeScene(string name, Action<GameObject> setup)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject go = new GameObject("WAKE UP - builds this dream when you press Play");
        setup(go);
        EditorSceneManager.SaveScene(scene, Dir + "/" + name + ".unity");
    }

    static bool AlreadyBuilt()
    {
        string path = Dir + "/Scene 1.unity";
        if (!File.Exists(path)) return false;
        string guid = AssetDatabase.FindAssets("DreamWorld t:MonoScript").FirstOrDefault();
        return guid != null && File.ReadAllText(path).Contains(guid);
    }

    // Creates (once) and selects Assets/Resources/WakeUpArt.asset, so its slots show in the Inspector.
    [MenuItem("Wake Up/Art Slots (use your own models)", priority = 10)]
    public static void OpenArtSlots()
    {
        const string path = "Assets/Resources/WakeUpArt.asset";
        WakeUpArt art = AssetDatabase.LoadAssetAtPath<WakeUpArt>(path);
        if (art == null)
        {
            Directory.CreateDirectory("Assets/Resources");
            art = ScriptableObject.CreateInstance<WakeUpArt>();
            AssetDatabase.CreateAsset(art, path);
            AssetDatabase.SaveAssets();
        }
        Selection.activeObject = art;
        EditorGUIUtility.PingObject(art);
    }

    // Without these, every TextMeshPro text is invisible.
    [MenuItem("Wake Up/Import TextMeshPro Fonts", priority = 20)]
    public static void EnsureTmpEssentials()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return;

        Type importer = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => { try { return a.GetType("TMPro.TMP_PackageResourceImporter"); } catch { return null; } })
            .FirstOrDefault(t => t != null);
        MethodInfo m = importer == null ? null : importer.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(x => x.Name == "ImportResources" && x.GetParameters().Length == 3);
        if (m != null)
        {
            m.Invoke(null, new object[] { true, false, false });
            Debug.Log("Wake Up: imported TextMeshPro Essential Resources.");
        }
        else if (!EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources"))
        {
            Debug.LogWarning("Wake Up: please import the TextMeshPro fonts: Window > TextMeshPro > Import TMP Essential Resources.");
        }
    }
}
#endif
