using UnityEngine;

// STANDALONE (v10). The hidden Keeper in Dream III: invisible until you are close.
// Between revealDistance and flickerDistance it flickers in and out of sight.
// Your fear still rises when it is near, and you can hear its footsteps.
// Reveal() makes it visible for good (used when it turns out to be the real Keeper).
public class HiddenKeeper : MonoBehaviour
{
    public float revealDistance = 8f;
    public float flickerDistance = 12f;

    Renderer[] renderers;
    Light[] lights;
    Transform player;
    bool shown = true;

    void Start()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        lights = GetComponentsInChildren<Light>(true);
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        Show(false);
    }

    void Update()
    {
        if (player == null) return;
        float d = Vector3.Distance(transform.position, player.position);
        bool visible = d < revealDistance || (d < flickerDistance && Random.value < 0.12f);
        if (visible != shown) Show(visible);
    }

    void Show(bool on)
    {
        shown = on;
        if (renderers != null) foreach (Renderer r in renderers) if (r != null) r.enabled = on;
        if (lights != null) foreach (Light l in lights) if (l != null) l.enabled = on;
    }

    public void Reveal()
    {
        Show(true);
        enabled = false;   // from now on other scripts (the cutscene) control how it looks
    }
}
