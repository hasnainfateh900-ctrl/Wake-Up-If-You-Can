using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// NEW (v9). Makes the Keeper's chase feel scary:
//  - Intensity rises while the Keeper hunts you and the closer it gets (0..1)
//  - Heartbeat races and turns uneven (palpitations) - PlayerHealth reads Intensity
//  - Camera shakes a little during the chase, and jolts when you get hit
//  - Heavy breathing, a low tension drone, a sting when the chase starts,
//    the Keeper's heavy footsteps and an occasional growl from where it is
// Added automatically to the Player in any scene that has a Keeper (original scenes and
// the standalone build). Sounds come from Assets/Resources/WakeUpAudio.
[DefaultExecutionOrder(1000)]   // after the camera has been placed for this frame
public class ChaseFX : MonoBehaviour
{
    public static float Intensity { get; private set; }

    [Header("Camera shake")]
    public float shakeAmount = 0.06f;      // metres at full intensity
    public float shakeRotation = 1.2f;     // degrees at full intensity
    [Header("Sound")]
    public float breathVolume = 0.55f;
    public float droneVolume = 0.5f;
    public float stingCooldown = 12f;

    static float kick;
    static bool hooked;

    KeeperChase[] keepers;
    AudioSource breath, drone;
    AudioSource[] keeperVoices;
    float[] nextStep;
    float nextGrowl, lastSting = -100f;
    bool wasChasing;
    PlayerHealth health;

    Transform shakenCam;
    Vector3 lastOffset, lastSetPos;
    Quaternion lastRotOffset = Quaternion.identity;

    // ---------------- automatic setup ----------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!hooked) { SceneManager.sceneLoaded += (s, m) => Attach(); hooked = true; }
        Attach();
    }

    static void Attach()
    {
        Intensity = 0f; kick = 0f;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null || p.GetComponent<ChaseFX>() != null) return;
        if (FindFirstObjectByType<KeeperChase>() == null) return;
        p.AddComponent<ChaseFX>();
    }

    public static void Kick(float amount) { kick = Mathf.Max(kick, amount); }

    void Start()
    {
        health = GetComponent<PlayerHealth>();
        keepers = FindObjectsByType<KeeperChase>(FindObjectsSortMode.None);
        breath = Loop("breath");
        drone = Loop("chase_drone");

        keeperVoices = new AudioSource[keepers.Length];
        nextStep = new float[keepers.Length];
        for (int i = 0; i < keepers.Length; i++)
        {
            AudioSource a = keepers[i].gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 4f;
            a.maxDistance = 40f;
            keeperVoices[i] = a;
        }
        nextGrowl = Time.time + 4f;
    }

    AudioSource Loop(string clipName)
    {
        AudioClip clip = ProceduralSfx.Get(clipName);
        if (clip == null) return null;
        AudioSource a = gameObject.AddComponent<AudioSource>();
        a.clip = clip; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f;
        a.Play();
        return a;
    }

    void OnDisable() { Intensity = 0f; }

    // ---------------- every frame ----------------

    void Update()
    {
        bool dead = health != null && health.IsDead;
        float target = 0f;
        bool chasingNow = false;
        Transform closest = null;
        float closestDist = float.MaxValue;

        if (!dead && keepers != null)
            foreach (KeeperChase k in keepers)
            {
                if (k == null || !k.IsChasing) continue;
                chasingNow = true;
                float d = Vector3.Distance(k.transform.position, transform.position);
                if (d < closestDist) { closestDist = d; closest = k.transform; }
            }

        if (chasingNow)
        {
            float closeness = 1f - Mathf.Clamp01((closestDist - 2f) / 18f);
            target = 0.35f + 0.65f * closeness;
        }

        float rate = target > Intensity ? 1.5f : 0.45f;
        Intensity = Mathf.MoveTowards(Intensity, target, Time.deltaTime * rate);
        kick = Mathf.MoveTowards(kick, 0f, Time.unscaledDeltaTime * 1.6f);

        // Sting when a chase begins
        if (chasingNow && !wasChasing && Time.time - lastSting > stingCooldown)
        {
            ProceduralSfx.Play2D("chase_sting", 0.8f);
            lastSting = Time.time;
        }
        wasChasing = chasingNow;

        // Breathing and drone follow the intensity
        float breathK = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, Intensity));
        if (breath != null) { breath.volume = breathVolume * breathK; breath.pitch = 1f + 0.25f * Intensity; }
        if (drone != null) drone.volume = droneVolume * Intensity;

        // Keeper footsteps and growls, from where the Keeper is
        if (keepers != null)
            for (int i = 0; i < keepers.Length; i++)
            {
                KeeperChase k = keepers[i];
                if (k == null || keeperVoices[i] == null) continue;
                NavMeshAgent agent = k.GetComponent<NavMeshAgent>();
                float speed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
                if (speed > 0.6f && Time.time >= nextStep[i])
                {
                    AudioClip step = ProceduralSfx.Get("keeper_step");
                    if (step != null) keeperVoices[i].PlayOneShot(step, Mathf.Lerp(0.5f, 1f, speed / 7f));
                    nextStep[i] = Time.time + Mathf.Lerp(0.6f, 0.32f, speed / 7f);
                }
                if (k.IsChasing && k.transform == closest && Time.time >= nextGrowl && closestDist < 16f)
                {
                    AudioClip growl = ProceduralSfx.Get("growl");
                    if (growl != null) keeperVoices[i].PlayOneShot(growl, 0.9f);
                    nextGrowl = Time.time + Random.Range(6f, 12f);
                }
            }
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Transform t = cam.transform;

        // Undo last frame's shake if nothing else moved the camera since (e.g. during the
        // intro or a cutscene), so the shake never builds up.
        if (t == shakenCam && t.position == lastSetPos)
        {
            t.position -= lastOffset;
            t.rotation = t.rotation * Quaternion.Inverse(lastRotOffset);
        }

        float amount = Time.timeScale > 0f ? Intensity * Intensity + kick : 0f;
        float tm = Time.time * 9f;
        Vector3 offset = new Vector3(Mathf.PerlinNoise(tm, 0.1f) - 0.5f, Mathf.PerlinNoise(0.2f, tm) - 0.5f, 0f) * 2f * shakeAmount * amount;
        Quaternion rot = Quaternion.Euler(
            (Mathf.PerlinNoise(tm, 5.3f) - 0.5f) * 2f * shakeRotation * amount,
            (Mathf.PerlinNoise(7.1f, tm) - 0.5f) * 2f * shakeRotation * amount,
            (Mathf.PerlinNoise(tm, 9.7f) - 0.5f) * 1.2f * shakeRotation * amount);

        Vector3 worldOffset = t.rotation * offset;
        t.position += worldOffset;
        t.rotation = t.rotation * rot;

        shakenCam = t;
        lastOffset = worldOffset;
        lastRotOffset = rot;
        lastSetPos = t.position;
    }
}
