using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// STANDALONE (v10). The real world. After the Keeper - wearing your face - turns to dust and
// the screen goes white, you open your eyes in a hospital bed. A heart monitor beeps. Morning
// light comes through the blinds. Someone is holding your hand; they never left.
// Then the title, the support message, the credits, and back to the main menu.
// If WakeUpArt has an "Ending Video", that video plays instead.
public class WakeUpRoom : MonoBehaviour
{
    public string mainMenuScene = "MainMenu";
    public string supportMessage = "If you or someone you know is struggling, please talk to someone you trust.\nIn the U.S., you can call or text 988 any time.";

    Camera cam;
    CutsceneScreen screen;
    Transform visitorHead;
    AudioSource beep, music;

    void Awake()
    {
        Time.timeScale = 1f;
        cam = CutsceneKit.MakeCamera(new Color(0.9f, 0.92f, 0.95f));
        screen = new CutsceneScreen();
        screen.fade.color = Color.white;
        screen.hint.text = "";
        Cursor.lockState = CursorLockMode.None; Cursor.visible = false;
    }

    IEnumerator Start()
    {
        WakeUpArt art = WakeUpArt.Get();
        if (art != null && art.endingVideo != null)
        {
            screen.fade.color = Color.clear;
            yield return CutsceneKit.PlayVideo(cam, art.endingVideo);
            screen.fade.color = Color.black;
            yield return LivingBetter(art);
            yield return Credits();
            yield break;
        }
        BuildRoom();
        yield return Story();
        yield return LivingBetter(art);
        yield return Credits();
    }

    IEnumerator Story()
    {
        // lying in bed, looking at the ceiling
        Vector3 eye = new Vector3(0f, 1.05f, -0.6f);
        cam.transform.position = eye;
        cam.transform.rotation = Quaternion.Euler(-75f, 0f, 0f);
        screen.Eyelids(1f);

        StartCoroutine(screen.FadeTo(new Color(1, 1, 1, 0), 4f));
        yield return Blink(1f, 0.25f, 1.2f);
        yield return Blink(0.25f, 0.7f, 0.5f);
        yield return Blink(0.7f, 0f, 0.8f);

        yield return screen.Say("Beep... beep... beep...", 1.8f, new Color(0.1f, 0.1f, 0.12f));

        // turn toward the window: morning light through the blinds
        yield return TurnTo(Quaternion.Euler(-30f, 70f, 0f), 3.5f);
        yield return screen.Say("A hospital room. Morning light through the blinds.", 2.2f, new Color(0.1f, 0.1f, 0.12f));

        // turn toward the chair: someone is holding your hand
        yield return TurnTo(Quaternion.Euler(18f, -62f, 0f), 3.5f);
        yield return screen.Say("Someone is holding your hand. They never left.", 2.4f, new Color(0.1f, 0.1f, 0.12f));

        // they look up
        if (visitorHead != null)
        {
            Quaternion from = visitorHead.localRotation, to = Quaternion.Euler(-15f, 25f, 0f);
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { visitorHead.localRotation = Quaternion.Slerp(from, to, t / 1.2f); yield return null; }
        }
        yield return screen.Say("\"...You're awake.\"", 2f, new Color(0.35f, 0.2f, 0.15f));
        yield return screen.Say("It is still heavy. But you are not carrying it alone anymore.", 3f, new Color(0.1f, 0.1f, 0.12f));
        if (music != null) StartCoroutine(FadeAudio(music, 0f, 4f));
        yield return screen.FadeTo(Color.black, 2.5f);
        if (beep != null) beep.Stop();
    }

    // ---------------- weeks later: trying to live better ----------------

    static readonly string[] BetterLines =
    {
        "He started saying how he really felt. First to his mom. Then to a counselor.",
        "Some days were still heavy. He learned that was okay.",
        "He slept. He went outside. He answered when his friends called.",
        "He stopped carrying everything alone."
    };

    IEnumerator LivingBetter(WakeUpArt art)
    {
        if (art != null && art.livingBetterVideo != null)
        {
            screen.fade.color = Color.clear;
            yield return CutsceneKit.PlayVideo(cam, art.livingBetterVideo);
            screen.fade.color = Color.black;
            yield break;
        }
        screen.fade.color = Color.black;
        yield return screen.Title("Weeks later.", 1.6f, Color.white, 56);

        GameObject old = GameObject.Find("HospitalRoom"); if (old != null) Destroy(old);
        GameObject oldSun = GameObject.Find("MorningSun"); if (oldSun != null) Destroy(oldSun);
        if (beep != null) beep.Stop();
        BuildSunrise();
        if (music != null) { music.volume = 0f; if (!music.isPlaying) music.Play(); StartCoroutine(FadeAudio(music, 0.5f, 3f)); }
        AudioSource birds = CutsceneKit.Loop(gameObject, "birds", 0.45f);

        StartCoroutine(screen.FadeTo(new Color(0, 0, 0, 0), 3f));
        StartCoroutine(SunriseCamera());
        Color text = new Color(0.12f, 0.08f, 0.06f);
        yield return new WaitForSeconds(1.5f);
        foreach (string line in BetterLines) yield return screen.Say(line, 2.4f, text);
        yield return screen.Say("I'm still here. And I'm glad I am.", 2.6f, new Color(0.25f, 0.12f, 0.05f));
        yield return new WaitForSeconds(0.8f);
        if (music != null) StartCoroutine(FadeAudio(music, 0f, 3f));
        if (birds != null) StartCoroutine(FadeAudio(birds, 0f, 3f));
        yield return screen.FadeTo(Color.black, 3f);
    }

    void BuildSunrise()
    {
        Color sky = new Color(1f, 0.78f, 0.56f);
        cam.backgroundColor = sky;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = sky; RenderSettings.fogDensity = 0.018f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.55f, 0.5f);

        Transform hill = new GameObject("Sunrise").transform;
        Material grass = Look.Lit(Color.white, 0.05f, Look.GroundTexture(new Color(0.42f, 0.55f, 0.25f), new Color(0.28f, 0.4f, 0.18f), new Color(0.9f, 0.85f, 0.4f), 5), 12f);
        CutsceneKit.Box("Ground", hill, new Vector3(0, -0.5f, 30), new Vector3(200, 1f, 200), grass);
        GameObject sunGo = new GameObject("Sunrise Sun"); sunGo.transform.SetParent(hill, false);
        sunGo.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
        Light sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1f, 0.75f, 0.5f); sun.intensity = 1.5f; sun.shadows = LightShadows.Soft;
        CutsceneKit.Box("SunDisc", hill, new Vector3(0, 6f, 140f), new Vector3(16f, 16f, 1f), Look.Glow(new Color(1f, 0.85f, 0.55f), 3f), PrimitiveType.Sphere);

        Material bark = Look.Lit(new Color(0.35f, 0.25f, 0.18f), 0.1f), leaves = Look.Lit(new Color(0.3f, 0.45f, 0.2f), 0.05f);
        System.Random rng = new System.Random(3);
        for (int i = 0; i < 26; i++)
        {
            float x = (float)rng.NextDouble() * 80f - 40f, z = 15f + (float)rng.NextDouble() * 70f;
            if (Mathf.Abs(x) < 6f) continue;
            float h = 4f + (float)rng.NextDouble() * 4f;
            CutsceneKit.Box("Trunk", hill, new Vector3(x, h * 0.5f, z), new Vector3(0.35f, h * 0.5f, 0.35f), bark, PrimitiveType.Cylinder);
            CutsceneKit.Box("Leaves", hill, new Vector3(x, h + 1.2f, z), new Vector3(3.2f, 2.6f, 3.2f), leaves, PrimitiveType.Sphere);
        }
        Material wood = Look.Lit(new Color(0.45f, 0.3f, 0.2f), 0.15f);
        CutsceneKit.Box("BenchSeat", hill, new Vector3(0, 0.45f, 6f), new Vector3(1.8f, 0.08f, 0.45f), wood);
        CutsceneKit.Box("BenchBack", hill, new Vector3(0, 0.75f, 6.22f), new Vector3(1.8f, 0.45f, 0.06f), wood);
        CutsceneKit.Box("LegL", hill, new Vector3(-0.8f, 0.22f, 6f), new Vector3(0.08f, 0.45f, 0.4f), wood);
        CutsceneKit.Box("LegR", hill, new Vector3(0.8f, 0.22f, 6f), new Vector3(0.08f, 0.45f, 0.4f), wood);

        // him, and the person who stayed - watching the sunrise together
        GameObject him = new GameObject("Him"); him.transform.SetParent(hill, false);
        him.transform.localPosition = new Vector3(-0.45f, 0f, 5.2f);
        him.AddComponent<PlayerAvatar>();
        GameObject mom = new GameObject("Her"); mom.transform.SetParent(hill, false);
        mom.transform.localPosition = new Vector3(0.5f, 0f, 5.2f);
        Material sweater = Look.Lit(new Color(0.62f, 0.36f, 0.30f), 0.05f), skin = Look.Lit(new Color(0.85f, 0.65f, 0.5f), 0.2f);
        CutsceneKit.Box("Body", mom.transform, new Vector3(0, 1.0f, 0), new Vector3(0.42f, 0.55f, 0.3f), sweater, PrimitiveType.Capsule);
        CutsceneKit.Box("Head", mom.transform, new Vector3(0, 1.72f, 0), new Vector3(0.24f, 0.28f, 0.25f), skin, PrimitiveType.Sphere);
        CutsceneKit.Box("Hair", mom.transform, new Vector3(0, 1.8f, 0.03f), new Vector3(0.27f, 0.22f, 0.27f), Look.Lit(new Color(0.12f, 0.09f, 0.07f), 0.2f), PrimitiveType.Sphere);
        CutsceneKit.Box("Legs", mom.transform, new Vector3(0, 0.4f, 0), new Vector3(0.3f, 0.4f, 0.22f), Look.Lit(new Color(0.2f, 0.22f, 0.3f), 0.1f), PrimitiveType.Capsule);
    }

    IEnumerator SunriseCamera()
    {
        Vector3 from = new Vector3(0.4f, 1.9f, 1.2f), to = new Vector3(0.1f, 1.7f, 3.4f);
        for (float t = 0; t < 22f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 22f);
            cam.transform.position = Vector3.Lerp(from, to, k);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0, 4f, 140f) - cam.transform.position);
            yield return null;
        }
    }

    IEnumerator Credits()
    {
        yield return screen.Title("WAKE UP IF YOU CAN", 2.6f, Color.white, 96);
        yield return screen.Title(supportMessage, 4f, new Color(0.85f, 0.85f, 0.9f), 40);
        yield return screen.Title("A game by\nHasnain · Mani · Carlos · Sazid\nUniversity of New Haven", 3f, new Color(0.9f, 0.85f, 1f), 44);
        yield return screen.Title("Thank you for playing.", 2f, Color.white, 50);
        string menu = SceneNames.Resolve(mainMenuScene);
        if (Application.CanStreamedLevelBeLoaded(menu)) SceneManager.LoadScene(menu);
    }

    IEnumerator Blink(float from, float to, float seconds)
    {
        for (float t = 0; t < seconds; t += Time.deltaTime) { screen.Eyelids(Mathf.Lerp(from, to, t / seconds)); yield return null; }
        screen.Eyelids(to);
        yield return new WaitForSeconds(0.25f);
    }

    IEnumerator TurnTo(Quaternion to, float seconds)
    {
        Quaternion from = cam.transform.rotation;
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            cam.transform.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
    }

    static IEnumerator FadeAudio(AudioSource a, float to, float seconds)
    {
        float from = a.volume;
        for (float t = 0; t < seconds; t += Time.deltaTime) { a.volume = Mathf.Lerp(from, to, t / seconds); yield return null; }
        a.volume = to;
    }

    void BuildRoom()
    {
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.64f, 0.68f);

        Transform room = new GameObject("HospitalRoom").transform;
        Material wall = Look.Lit(new Color(0.86f, 0.89f, 0.9f), 0.1f);
        Material floor = Look.Lit(new Color(0.72f, 0.74f, 0.75f), 0.35f);
        Material metal = Look.Lit(new Color(0.7f, 0.72f, 0.75f), 0.7f);
        Material sheet = Look.Lit(new Color(0.95f, 0.96f, 0.97f), 0.05f);
        Material blanket = Look.Lit(new Color(0.55f, 0.68f, 0.78f), 0.05f);
        Material sweater = Look.Lit(new Color(0.62f, 0.36f, 0.30f), 0.05f);
        Material skin = Look.Lit(CharacterSettings.SkinTones[Mathf.Clamp(CharacterSettings.Skin, 0, CharacterSettings.SkinTones.Length - 1)], 0.2f);
        Material hair = Look.Lit(new Color(0.12f, 0.09f, 0.07f), 0.2f);

        CutsceneKit.Box("Floor", room, new Vector3(0, -0.05f, 0), new Vector3(6, 0.1f, 6), floor);
        CutsceneKit.Box("Ceiling", room, new Vector3(0, 2.9f, 0), new Vector3(6, 0.1f, 6), wall);
        CutsceneKit.Box("Back", room, new Vector3(0, 1.45f, 3f), new Vector3(6, 2.9f, 0.1f), wall);
        CutsceneKit.Box("Front", room, new Vector3(0, 1.45f, -3f), new Vector3(6, 2.9f, 0.1f), wall);
        CutsceneKit.Box("Left", room, new Vector3(-3f, 1.45f, 0), new Vector3(0.1f, 2.9f, 6), wall);
        // right wall with a window opening (four pieces)
        CutsceneKit.Box("RightLow", room, new Vector3(3f, 0.45f, 0), new Vector3(0.1f, 0.9f, 6), wall);
        CutsceneKit.Box("RightHigh", room, new Vector3(3f, 2.55f, 0), new Vector3(0.1f, 0.7f, 6), wall);
        CutsceneKit.Box("RightA", room, new Vector3(3f, 1.5f, -2f), new Vector3(0.1f, 1.4f, 2f), wall);
        CutsceneKit.Box("RightB", room, new Vector3(3f, 1.5f, 2f), new Vector3(0.1f, 1.4f, 2f), wall);
        CutsceneKit.Box("Sky", room, new Vector3(3.6f, 1.5f, 0), new Vector3(0.05f, 1.6f, 2.4f), Look.Glow(new Color(1f, 0.92f, 0.75f), 1.6f));
        for (int i = 0; i < 9; i++)   // blinds: stripes of morning light
            CutsceneKit.Box("Blind", room, new Vector3(2.92f, 0.9f + i * 0.15f, 0), new Vector3(0.04f, 0.05f, 2.1f), Look.Lit(new Color(0.95f, 0.95f, 0.92f), 0.2f));
        GameObject sunGo = new GameObject("MorningSun");
        sunGo.transform.rotation = Quaternion.Euler(22f, -95f, 0f);
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional; sun.color = new Color(1f, 0.88f, 0.68f); sun.intensity = 1.6f; sun.shadows = LightShadows.Soft;

        // bed (you are lying in it)
        CutsceneKit.Box("BedFrame", room, new Vector3(0, 0.35f, 0.3f), new Vector3(1.1f, 0.3f, 2.2f), metal);
        CutsceneKit.Box("Mattress", room, new Vector3(0, 0.6f, 0.3f), new Vector3(1.0f, 0.2f, 2.1f), sheet);
        CutsceneKit.Box("Blanket", room, new Vector3(0, 0.74f, 0.65f), new Vector3(1.05f, 0.1f, 1.4f), blanket);
        CutsceneKit.Box("Hand", room, new Vector3(-0.45f, 0.8f, 0.1f), new Vector3(0.09f, 0.05f, 0.18f), skin);

        // heart monitor
        Transform mon = new GameObject("Monitor").transform; mon.SetParent(room, false); mon.localPosition = new Vector3(0.95f, 0, -0.9f);
        CutsceneKit.Box("Pole", mon, new Vector3(0, 0.7f, 0), new Vector3(0.04f, 1.4f, 0.04f), metal, PrimitiveType.Cylinder);
        CutsceneKit.Box("Body", mon, new Vector3(0, 1.45f, 0), new Vector3(0.45f, 0.32f, 0.12f), Look.Lit(new Color(0.2f, 0.22f, 0.24f), 0.3f));
        CutsceneKit.Box("Screen", mon, new Vector3(0, 1.45f, 0.065f), new Vector3(0.38f, 0.24f, 0.01f), Look.Glow(new Color(0.2f, 1f, 0.45f), 1.3f));

        // flowers on the table - someone brought them
        CutsceneKit.Box("Table", room, new Vector3(-1.1f, 0.5f, 1.4f), new Vector3(0.5f, 0.04f, 0.5f), Look.Lit(new Color(0.75f, 0.68f, 0.58f), 0.2f));
        CutsceneKit.Box("Vase", room, new Vector3(-1.1f, 0.65f, 1.4f), new Vector3(0.12f, 0.13f, 0.12f), Look.Lit(new Color(0.55f, 0.7f, 0.85f), 0.8f), PrimitiveType.Cylinder);
        Color[] petals = { new Color(1f, 0.85f, 0.3f), new Color(0.95f, 0.5f, 0.55f), new Color(1f, 1f, 0.95f) };
        for (int i = 0; i < 7; i++)
            CutsceneKit.Box("Flower", room, new Vector3(-1.1f + Mathf.Cos(i) * 0.08f, 0.88f + (i % 3) * 0.04f, 1.4f + Mathf.Sin(i) * 0.08f), Vector3.one * 0.08f, Look.Lit(petals[i % 3], 0.2f), PrimitiveType.Sphere);

        // the visitor in the chair, holding your hand
        Transform v = new GameObject("Visitor").transform; v.SetParent(room, false); v.localPosition = new Vector3(-1.05f, 0, 0.0f); v.localRotation = Quaternion.Euler(0, 90f, 0);
        CutsceneKit.Box("Chair", v, new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.06f, 0.5f), Look.Lit(new Color(0.35f, 0.3f, 0.28f), 0.2f));
        CutsceneKit.Box("Body", v, new Vector3(0, 0.9f, 0.02f), new Vector3(0.42f, 0.5f, 0.28f), sweater, PrimitiveType.Capsule);
        CutsceneKit.Box("Arm", v, new Vector3(0.12f, 0.85f, 0.38f), new Vector3(0.1f, 0.32f, 0.1f), sweater, PrimitiveType.Capsule).transform.localRotation = Quaternion.Euler(70f, 0, 0);
        CutsceneKit.Box("HandV", v, new Vector3(0.12f, 0.8f, 0.62f), new Vector3(0.09f, 0.05f, 0.14f), Look.Lit(new Color(0.85f, 0.65f, 0.5f), 0.2f));
        visitorHead = new GameObject("HeadPivot").transform; visitorHead.SetParent(v, false); visitorHead.localPosition = new Vector3(0, 1.35f, 0.05f);
        visitorHead.localRotation = Quaternion.Euler(25f, 0, 0);
        CutsceneKit.Box("Head", visitorHead, new Vector3(0, 0.13f, 0), new Vector3(0.24f, 0.28f, 0.25f), Look.Lit(new Color(0.85f, 0.65f, 0.5f), 0.2f), PrimitiveType.Sphere);
        CutsceneKit.Box("Hair", visitorHead, new Vector3(0, 0.2f, -0.03f), new Vector3(0.27f, 0.22f, 0.27f), hair, PrimitiveType.Sphere);

        beep = CutsceneKit.Loop(gameObject, "beep", 0.35f);
        music = CutsceneKit.Loop(gameObject, "ambient_wake", 0.5f);
    }
}
