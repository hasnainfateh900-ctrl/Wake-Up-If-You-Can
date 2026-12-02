using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// STANDALONE (v10). The opening cutscene, played after the character screen and before
// Dream I. A young man (your customised character) alone in his room at night. Rain, a
// ticking clock, a lamp. His phone will not stop: rent, exams, his boss, his family.
// Papers pile up, the walls close in, his heartbeat races... until he collapses and
// falls into the long sleep. Space / Enter / click skips it.
// If WakeUpArt has a "Prologue Video", that video plays instead.
public class PrologueWorld : MonoBehaviour
{
    public string nextScene = "Scene 1";

    static readonly string[][] Problems =
    {
        new[] { "Landlord", "Rent is due tomorrow." },
        new[] { "University", "Final exam: 8:00 AM. Don't be late." },
        new[] { "Mom", "Why aren't you answering?" },
        new[] { "Work", "You're late again. This is your last warning." },
        new[] { "Bank", "Payment declined: insufficient funds." },
        new[] { "Dad", "Don't disappoint us. Not again." },
        new[] { "Group chat", "47 new messages" },
        new[] { "Reminder", "Assignment overdue (3 days)" },
        new[] { "Professor", "We need to talk about your grades." },
        new[] { "Mom", "Why can't you be like your brother?" },
        new[] { "Work", "We need you this weekend. And next." },
        new[] { "Friend", "You never come out anymore." },
        new[] { "Calendar", "Interview - tomorrow 9:00" },
        new[] { "Bank", "Overdraft fee charged" },
        new[] { "Everyone", "Are you okay?" },
        new[] { "Reminder", "Sleep: 3 hours" }
    };

    Transform room, walls, papers, character, phone, clockHand, lampHead;
    Light lamp;
    AudioSource rain, tick, heart, voices, drone;
    Camera cam;
    CutsceneScreen screen;
    bool skipping;

    void Awake()
    {
        Time.timeScale = 1f;
        cam = CutsceneKit.MakeCamera(new Color(0.02f, 0.02f, 0.04f));
        screen = new CutsceneScreen();
        DreamWorld.EnsureEventSystem(null);
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    IEnumerator Start()
    {
        WakeUpArt art = WakeUpArt.Get();
        if (art != null && art.prologueVideo != null)
        {
            screen.fade.color = Color.clear;
            screen.hint.text = "";
            yield return CutsceneKit.PlayVideo(cam, art.prologueVideo);
            Next();
            yield break;
        }
        BuildRoom();
        StartCoroutine(SkipWatcher());
        yield return Story();
        Next();
    }

    IEnumerator SkipWatcher()
    {
        yield return new WaitForSeconds(0.5f);
        while (!skipping) { if (CutsceneKit.SkipPressed()) { skipping = true; Next(); } yield return null; }
    }

    void Next()
    {
        if (!this) return;
        skipping = true;
        StopAllCoroutines();
        string target = SceneNames.Resolve(nextScene);
        if (Application.CanStreamedLevelBeLoaded(target)) SceneManager.LoadScene(target);
        else Debug.LogError("Prologue: scene '" + nextScene + "' is not in Build Settings.");
    }

    // ---------------- the story ----------------

    IEnumerator Story()
    {
        System.Random rng = new System.Random(7);
        StartCoroutine(CameraMove());
        StartCoroutine(screen.FadeTo(Color.clear, 2.5f));
        yield return new WaitForSeconds(1.5f);
        yield return screen.Say("He always said he was fine.", 2.2f);
        yield return screen.Say("Nobody asked twice.", 1.8f);

        // the phone starts and will not stop
        float gap = 2.2f;
        for (int i = 0; i < Problems.Length; i++)
        {
            Notify(Problems[i][0], Problems[i][1], rng);
            if (i == 5) StartCoroutine(screen.Say("Every day, a little more.", 2.4f));
            if (i == 9 && voices != null) StartCoroutine(Ramp(voices, 0.5f, 4f));
            if (i == 11) StartCoroutine(screen.Say("Too much.", 1.4f));
            yield return new WaitForSeconds(gap);
            gap = Mathf.Max(0.35f, gap * 0.82f);
        }

        // overload: everything at once
        if (drone != null) StartCoroutine(Ramp(drone, 0.55f, 3f));
        for (int i = 0; i < 26; i++)
        {
            string[] p = Problems[rng.Next(Problems.Length)];
            Notify(p[0], p[1], rng);
            yield return new WaitForSeconds(0.12f);
        }
        StartCoroutine(screen.Say("I can't breathe.", 1.2f, new Color(1f, 0.8f, 0.8f)));
        yield return new WaitForSeconds(2.2f);
        StartCoroutine(screen.Say("I just want it to stop.", 1.6f, new Color(1f, 0.8f, 0.8f)));
        yield return new WaitForSeconds(2.4f);

        // collapse
        screen.ClearCards();
        if (voices != null) voices.Stop();
        if (drone != null) drone.Stop();
        if (tick != null) tick.Stop();
        if (lamp != null) lamp.enabled = false;
        ProceduralSfx.Play2D("hit", 0.9f);
        ChaseFX.Kick(0f);
        StartCoroutine(Collapse());
        screen.tint.color = new Color(0, 0, 0, 0);
        if (heart != null) StartCoroutine(SlowHeart());
        yield return screen.FadeTo(Color.black, 2.5f);
        if (rain != null) StartCoroutine(Ramp(rain, 0f, 2f));
        yield return new WaitForSeconds(1.2f);

        yield return screen.Title("Three days later, he still hasn't woken up.", 2.4f, Color.white, 46);
        yield return screen.Title("Somewhere deep inside,\npart of him doesn't want to.", 2.6f, new Color(0.85f, 0.8f, 1f), 46);
        yield return new WaitForSeconds(0.5f);
    }

    void Notify(string app, string msg, System.Random rng)
    {
        screen.Card(app, msg, rng);
        ProceduralSfx.Play2D(ProceduralSfx.Get("ping") != null ? "ping" : "click", 0.7f);
        StartCoroutine(Buzz());
        StartCoroutine(Stress());
    }

    IEnumerator Stress()
    {
        // every message: papers pile up, the room shrinks, the heart beats faster
        if (papers != null)
        {
            Material paper = Look.Lit(new Color(0.92f, 0.92f, 0.88f), 0.1f);
            int n = papers.childCount;
            CutsceneKit.Box("Paper", papers, new Vector3(Random.Range(-0.05f, 0.05f), 0.012f * n, Random.Range(-0.05f, 0.05f)),
                new Vector3(0.32f, 0.01f, 0.42f), paper).transform.localRotation = Quaternion.Euler(0, Random.Range(-12f, 12f), 0);
        }
        if (walls != null) walls.localScale = Vector3.Max(new Vector3(walls.localScale.x * 0.99f, 1f, walls.localScale.z * 0.99f), new Vector3(0.85f, 1f, 0.85f));
        if (heart != null) { heart.pitch = Mathf.Min(2.4f, heart.pitch + 0.08f); heart.volume = Mathf.Min(1f, heart.volume + 0.05f); }
        if (lamp != null) lamp.intensity = Random.Range(0.6f, 2.4f);
        float a = screen.tint.color.a;
        screen.tint.color = new Color(0.6f, 0f, 0.05f, Mathf.Min(0.35f, a + 0.02f));
        yield return new WaitForSeconds(0.12f);
        if (lamp != null) lamp.intensity = 2.2f;
    }

    IEnumerator Buzz()
    {
        if (phone == null) yield break;
        Vector3 p = phone.localPosition;
        for (float t = 0; t < 0.35f; t += Time.deltaTime)
        {
            phone.localPosition = p + new Vector3(Random.Range(-0.01f, 0.01f), 0, Random.Range(-0.01f, 0.01f));
            yield return null;
        }
        phone.localPosition = p;
    }

    IEnumerator CameraMove()
    {
        Vector3 from = new Vector3(-2.6f, 2.1f, -2.4f), to = new Vector3(-0.9f, 1.55f, -0.7f);
        float t = 0f, total = 34f;
        while (true)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / total));
            float shake = Mathf.Clamp01((t - 18f) / 14f) * 0.03f;
            Vector3 pos = Vector3.Lerp(from, to, k) + new Vector3(Mathf.PerlinNoise(t * 3f, 0) - 0.5f, Mathf.PerlinNoise(0, t * 3f) - 0.5f, 0) * shake * 2f;
            pos.y += Mathf.Sin(t * 0.6f) * 0.03f;
            cam.transform.position = pos;
            Vector3 look = character != null ? character.position + Vector3.up * 1.3f : Vector3.zero;
            cam.transform.rotation = Quaternion.LookRotation(look - pos);
            if (clockHand != null) clockHand.Rotate(0f, 0f, -Time.deltaTime * (90f + t * 25f), Space.Self);
            yield return null;
        }
    }

    IEnumerator Collapse()
    {
        if (character == null) yield break;
        Quaternion start = character.rotation;
        Quaternion end = start * Quaternion.Euler(-82f, 0, 12f);
        for (float t = 0; t < 0.7f; t += Time.deltaTime)
        {
            float k = t / 0.7f;
            character.rotation = Quaternion.Slerp(start, end, k * k);
            yield return null;
        }
        character.rotation = end;
    }

    IEnumerator SlowHeart()
    {
        for (float t = 0; t < 4f; t += Time.deltaTime)
        {
            heart.pitch = Mathf.Lerp(2.2f, 0.45f, t / 4f);
            heart.volume = Mathf.Lerp(1f, 0f, t / 4f);
            yield return null;
        }
        heart.Stop();
    }

    static IEnumerator Ramp(AudioSource a, float to, float seconds)
    {
        if (a == null) yield break;
        float from = a.volume;
        for (float t = 0; t < seconds; t += Time.deltaTime) { if (a == null) yield break; a.volume = Mathf.Lerp(from, to, t / seconds); yield return null; }
        if (a != null) a.volume = to;
    }

    // ---------------- the room ----------------

    void BuildRoom()
    {
        RenderSettings.skybox = null;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.04f); RenderSettings.fogDensity = 0.06f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.11f, 0.16f);

        room = new GameObject("Room").transform;
        Material wall = Look.Lit(new Color(0.22f, 0.24f, 0.30f), 0.05f);
        Material floor = Look.Lit(new Color(0.20f, 0.15f, 0.12f), 0.15f);
        Material wood = Look.Lit(new Color(0.30f, 0.20f, 0.14f), 0.2f);
        Material dark = Look.Lit(new Color(0.05f, 0.05f, 0.06f), 0.4f);
        Material cloth = Look.Lit(new Color(0.25f, 0.28f, 0.38f), 0.05f);

        CutsceneKit.Box("Floor", room, new Vector3(0, -0.05f, 0), new Vector3(7, 0.1f, 6), floor);
        walls = new GameObject("Walls").transform; walls.SetParent(room, false);
        CutsceneKit.Box("Ceiling", walls, new Vector3(0, 2.8f, 0), new Vector3(7, 0.1f, 6), wall);
        CutsceneKit.Box("WallBack", walls, new Vector3(0, 1.4f, 3f), new Vector3(7, 2.8f, 0.1f), wall);
        CutsceneKit.Box("WallLeft", walls, new Vector3(-3.5f, 1.4f, 0), new Vector3(0.1f, 2.8f, 6), wall);
        CutsceneKit.Box("WallRight", walls, new Vector3(3.5f, 1.4f, 0), new Vector3(0.1f, 2.8f, 6), wall);
        CutsceneKit.Box("WallFront", walls, new Vector3(0, 1.4f, -3f), new Vector3(7, 2.8f, 0.1f), wall);

        // window with rain and cold moonlight
        CutsceneKit.Box("Window", walls, new Vector3(1.6f, 1.6f, 2.94f), new Vector3(1.6f, 1.1f, 0.02f), Look.Glow(new Color(0.25f, 0.35f, 0.55f), 0.9f));
        CutsceneKit.PointLight(room, new Vector3(1.6f, 1.6f, 2.4f), new Color(0.45f, 0.55f, 0.85f), 5f, 1.2f);
        ParticleSystem rainFx = ForestBuilder.Particles("rain", room, Color.white);
        Object.DestroyImmediate(rainFx.GetComponent<FollowCameraFlat>());
        rainFx.transform.localPosition = new Vector3(1.6f, 0.4f, 2.85f);
        var sh = rainFx.shape; sh.position = new Vector3(0, 1.8f, 0); sh.scale = new Vector3(1.5f, 0.1f, 0.05f);
        var em = rainFx.emission; em.rateOverTime = 120f;

        // desk, lamp, papers, phone
        Transform desk = new GameObject("Desk").transform; desk.SetParent(room, false); desk.localPosition = new Vector3(0.2f, 0, 1.9f);
        CutsceneKit.Box("Top", desk, new Vector3(0, 0.75f, 0), new Vector3(1.5f, 0.05f, 0.7f), wood);
        foreach (Vector2 l in new[] { new Vector2(-0.7f, -0.3f), new Vector2(0.7f, -0.3f), new Vector2(-0.7f, 0.3f), new Vector2(0.7f, 0.3f) })
            CutsceneKit.Box("Leg", desk, new Vector3(l.x, 0.37f, l.y), new Vector3(0.05f, 0.74f, 0.05f), wood);
        lampHead = new GameObject("Lamp").transform; lampHead.SetParent(desk, false); lampHead.localPosition = new Vector3(-0.55f, 0.78f, 0.15f);
        CutsceneKit.Box("Stem", lampHead, new Vector3(0, 0.22f, 0), new Vector3(0.03f, 0.22f, 0.03f), dark, PrimitiveType.Cylinder);
        Look.Solid("Shade", lampHead, Look.Cone(12), Look.Glow(new Color(1f, 0.8f, 0.5f), 0.6f), new Vector3(0, 0.38f, 0), Quaternion.identity, new Vector3(0.22f, 0.16f, 0.22f));
        lamp = CutsceneKit.PointLight(lampHead, new Vector3(0, 0.35f, 0), new Color(1f, 0.78f, 0.5f), 4.5f, 2.2f, true);
        papers = new GameObject("Papers").transform; papers.SetParent(desk, false); papers.localPosition = new Vector3(0.25f, 0.78f, 0f);
        phone = CutsceneKit.Box("Phone", desk, new Vector3(-0.15f, 0.785f, -0.12f), new Vector3(0.08f, 0.012f, 0.16f), dark).transform;
        CutsceneKit.Box("Screen", phone, new Vector3(0, 0.6f, 0), new Vector3(0.9f, 0.2f, 0.9f), Look.Glow(new Color(0.6f, 0.8f, 1f), 1.5f));

        // bed and wall clock
        Transform bed = new GameObject("Bed").transform; bed.SetParent(room, false); bed.localPosition = new Vector3(-2.4f, 0, 1.2f);
        CutsceneKit.Box("Frame", bed, new Vector3(0, 0.25f, 0), new Vector3(1.1f, 0.5f, 2.1f), wood);
        CutsceneKit.Box("Blanket", bed, new Vector3(0, 0.55f, -0.2f), new Vector3(1.05f, 0.12f, 1.6f), cloth);
        CutsceneKit.Box("Pillow", bed, new Vector3(0, 0.6f, 0.75f), new Vector3(0.7f, 0.12f, 0.35f), Look.Lit(new Color(0.8f, 0.8f, 0.78f), 0.1f));
        Transform clock = CutsceneKit.Box("Clock", room, new Vector3(-0.9f, 2.1f, 2.93f), new Vector3(0.45f, 0.02f, 0.45f), Look.Glow(new Color(0.9f, 0.9f, 0.85f), 0.4f), PrimitiveType.Cylinder).transform;
        clock.localRotation = Quaternion.Euler(90, 0, 0);
        Transform pivot = new GameObject("HandPivot").transform; pivot.SetParent(room, false); pivot.localPosition = new Vector3(-0.9f, 2.1f, 2.9f);
        CutsceneKit.Box("Hand", pivot, new Vector3(0, 0.09f, 0), new Vector3(0.015f, 0.18f, 0.01f), dark);
        clockHand = pivot;

        // him - your customised character, standing at the desk, head down
        GameObject guy = new GameObject("Him");
        guy.transform.SetParent(room, false);
        guy.transform.localPosition = new Vector3(0.1f, 0, 1.2f);
        guy.transform.localRotation = Quaternion.Euler(8f, 0, 0);
        guy.AddComponent<PlayerAvatar>();
        character = guy.transform;

        // sound
        rain = CutsceneKit.Loop(gameObject, "rain", 0.45f);
        tick = CutsceneKit.Loop(gameObject, "tick", 0.5f);
        heart = CutsceneKit.Loop(gameObject, "heartbeat", 0.3f);
        if (heart != null) heart.pitch = 0.9f;
        voices = CutsceneKit.Loop(gameObject, "voices", 0f);
        drone = CutsceneKit.Loop(gameObject, "chase_drone", 0f);
    }
}
