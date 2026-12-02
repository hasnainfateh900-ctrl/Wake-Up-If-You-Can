using UnityEngine;

// NEW. Makes scene loading forgiving about how a scene file is named, so
// "Scene 1", "Scene_1" and "Scene1" all work (same for "MainMenu" / "Main Menu").
public static class SceneNames
{
    public static string Resolve(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return sceneName;
        if (Application.CanStreamedLevelBeLoaded(sceneName)) return sceneName;
        string[] variants =
        {
            sceneName.Replace(" ", "_"),
            sceneName.Replace("_", " "),
            sceneName.Replace(" ", "").Replace("_", ""),
            sceneName.Replace("MainMenu", "Main Menu"),
            sceneName.Replace("Main Menu", "MainMenu")
        };
        foreach (string v in variants)
            if (Application.CanStreamedLevelBeLoaded(v)) return v;
        return sceneName;
    }
}
