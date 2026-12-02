using UnityEngine;

// STANDALONE (v10).
// Small scale-in animation for notification cards.
public class PopIn : MonoBehaviour
{
    float t;
    public void Begin() { t = 0f; }
    void Update()
    {
        if (t >= 1f) { enabled = false; return; }
        t += Time.deltaTime * 6f;
        float k = Mathf.Clamp01(t);
        transform.localScale = Vector3.one * (0.6f + 0.4f * (1f - (1f - k) * (1f - k)) + Mathf.Sin(k * Mathf.PI) * 0.06f);
    }
}
