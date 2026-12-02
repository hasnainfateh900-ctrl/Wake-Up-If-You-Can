using UnityEngine;
using TMPro;
using System.Collections;

// NEW. Shows a memory's line of story at the bottom of the screen for a few seconds,
// fading in and out (used when a memory is released).
public class MemoryWhisper : MonoBehaviour
{
    private static MemoryWhisper instance;
    private TextMeshProUGUI text;
    private Coroutine running;

    public static void Show(string line, float seconds = 4.5f)
    {
        if (instance == null)
        {
            Canvas c = RuntimeUI.CreateCanvas("MemoryWhisper", 20);
            instance = c.gameObject.AddComponent<MemoryWhisper>();
            instance.text = RuntimeUI.Text("Line", c.transform, "", 40, Color.white, TextAlignmentOptions.Center);
            RuntimeUI.Place(instance.text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1500, 160));
            instance.text.fontStyle = FontStyles.Italic;
        }
        if (instance.running != null) instance.StopCoroutine(instance.running);
        float voice = VoiceOver.Speak(line);
        instance.running = instance.StartCoroutine(instance.Run(line, Mathf.Max(seconds, voice)));
    }

    IEnumerator Run(string line, float seconds)
    {
        text.text = line;
        yield return Fade(0f, 1f, 0.8f);
        yield return new WaitForSecondsRealtime(seconds);
        yield return Fade(1f, 0f, 1.2f);
        running = null;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            text.color = new Color(1f, 0.95f, 0.85f, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        text.color = new Color(1f, 0.95f, 0.85f, to);
    }
}
