using UnityEngine;

// STANDALONE.
// Slow drifting camera for the main menu background.
public class MenuCameraDrift : MonoBehaviour
{
    public Vector3 from = new Vector3(0, 2.2f, -44f), to = new Vector3(0, 2.6f, -24f);
    public float seconds = 60f;
    float t;

    void Update()
    {
        t += Time.unscaledDeltaTime / seconds;
        float k = Mathf.PingPong(t, 1f);
        k = k * k * (3f - 2f * k);
        Vector3 p = Vector3.Lerp(from, to, k);
        p.y += ForestBuilder.Height(p.x, p.z);
        transform.position = p;
        float sway = Mathf.Sin(Time.unscaledTime * 0.15f) * 6f;
        transform.rotation = Quaternion.Euler(4f, sway, 0f);
    }
}
