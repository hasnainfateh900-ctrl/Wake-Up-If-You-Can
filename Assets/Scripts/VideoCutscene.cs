using System.Collections;
using UnityEngine;
using UnityEngine.Video;

// NEW (v13). Plays a video clip full screen (e.g. an AI-made cutscene) until it ends or the
// player presses Space / Enter / Esc / click.
public static class VideoCutscene
{
    public static IEnumerator Play(Camera cam, VideoClip clip)
    {
        if (clip == null) yield break;
        if (cam == null) cam = Camera.main;
        if (cam == null) yield break;
        VoiceOver.Stop();
        VideoPlayer vp = cam.gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.clip = clip;
        vp.renderMode = VideoRenderMode.CameraNearPlane;
        vp.targetCamera = cam;
        vp.aspectRatio = VideoAspectRatio.FitInside;
        vp.audioOutputMode = VideoAudioOutputMode.Direct;
        bool done = false;
        vp.loopPointReached += _ => done = true;
        vp.Prepare();
        float wait = 0f;
        while (!vp.isPrepared && wait < 10f) { wait += Time.unscaledDeltaTime; yield return null; }
        vp.Play();
        yield return null; yield return null;
        while (!done && !SkipPressed()) yield return null;
        vp.Stop();
        Object.Destroy(vp);
    }

    public static bool SkipPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0);
#endif
    }
}
