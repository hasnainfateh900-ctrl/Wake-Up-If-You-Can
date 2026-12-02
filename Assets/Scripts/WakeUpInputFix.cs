using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// NEW (v9b). Makes every menu button clickable in any project.
// New Unity 6 projects only allow the NEW Input System, but scenes made earlier use the old
// "Standalone Input Module" on their EventSystem, so clicks never reach the buttons.
// In every scene this script:
//   - swaps the old module for the new "Input System UI Input Module" when needed
//   - adds an EventSystem if a scene has menus but no EventSystem
// Runs by itself; nothing to set up.
public static class WakeUpInputFix
{
    static bool hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!hooked) { SceneManager.sceneLoaded += (s, m) => Fix(); hooked = true; }
        Fix();
    }

    static void Fix()
    {
        EventSystem es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            if (Object.FindFirstObjectByType<UnityEngine.UI.GraphicRaycaster>() == null) return;
            GameObject go = new GameObject("EventSystem");
            es = go.AddComponent<EventSystem>();
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        // Only the new Input System is on: the old module cannot read the mouse.
        StandaloneInputModule old = es.GetComponent<StandaloneInputModule>();
        if (old != null) Object.DestroyImmediate(old);
        if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
        {
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            Debug.Log("Wake Up: menu input switched to the new Input System so buttons can be clicked.");
        }
#else
        if (es.GetComponent<BaseInputModule>() == null)
        {
#if ENABLE_INPUT_SYSTEM
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.gameObject.AddComponent<StandaloneInputModule>();
#endif
        }
#endif
    }
}
