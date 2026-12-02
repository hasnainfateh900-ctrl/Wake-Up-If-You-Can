using System.Collections;
using UnityEngine;

// STANDALONE (v10). A fake memory crystal for Dream III. It looks almost like a real one
// (its glow flickers very slightly - the only tell). Touch it and it shatters: a scream,
// a fear spike, the camera jolts, it whispers a lie, and every Keeper hears where you are.
[RequireComponent(typeof(Collider))]
public class FakeCrystal : MonoBehaviour
{
    public float fearSpike = 25f;
    public float alertSeconds = 8f;
    public float alertRange = 60f;
    public string[] lies =
    {
        "Not this one. It was never real.",
        "You're not enough. You never were.",
        "Nobody is waiting for you.",
        "Stay. It's easier here."
    };

    bool broken;
    Light glow;
    float baseIntensity;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        glow = GetComponentInChildren<Light>();
        if (glow != null) baseIntensity = glow.intensity;
    }

    void Update()
    {
        if (glow != null && !broken)
            glow.intensity = baseIntensity * (Random.value < 0.04f ? 0.55f : 1f);   // the subtle tell
    }

    void OnTriggerEnter(Collider other)
    {
        if (broken) return;
        if (!(other.CompareTag("Player") || other.transform.root.CompareTag("Player"))) return;
        broken = true;

        ProceduralSfx.Play(ProceduralSfx.Get("shatter") != null ? "shatter" : "sting", transform.position, 1f);
        ProceduralSfx.Play2D("sting", 0.6f);
        if (FearMeter.Instance != null) FearMeter.Instance.AddFear(fearSpike);
        ChaseFX.Kick(0.6f);
        if (lies != null && lies.Length > 0) MemoryWhisper.Show(lies[Random.Range(0, lies.Length)]);

        foreach (KeeperChase k in FindObjectsByType<KeeperChase>(FindObjectsSortMode.None))
            if (k != null) k.StartCoroutine(Alert(k, alertRange, alertSeconds));

        StartCoroutine(Shatter());
    }

    static IEnumerator Alert(KeeperChase k, float range, float seconds)
    {
        float old = k.detectionRange;
        k.detectionRange = Mathf.Max(old, range);
        yield return new WaitForSeconds(seconds);
        if (k != null && k.detectionRange == Mathf.Max(old, range)) k.detectionRange = old;
    }

    IEnumerator Shatter()
    {
        Vector3 start = transform.localScale;
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            transform.localScale = start * (1f + t * 1.5f) * (1f - t / 0.35f);
            if (glow != null) glow.intensity = baseIntensity * 3f * (1f - t / 0.35f);
            yield return null;
        }
        Destroy(gameObject);
    }
}
