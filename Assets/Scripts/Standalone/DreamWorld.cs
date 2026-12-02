using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// STANDALONE. Put ONE of these in an empty scene and press Play: it builds the whole dream
// (forest, fog, light, crystals, exit light, player, camera, the Keeper, HUD, Game Over,
// Pause, intro) and connects all the original game scripts to it.
// The editor menu "Wake Up > Build Standalone Game" creates the scenes for you.
public class DreamWorld : MonoBehaviour
{
    public DreamKind dream = DreamKind.Sadness;
    public int seed = 0;   // 0 = a fixed layout per dream

    NavMeshDataInstance navInstance;

    void Awake()
    {
        Time.timeScale = 1f;
        DreamTheme th = DreamTheme.For(dream);
        int s = seed != 0 ? seed : 1000 + (int)dream * 77;

        // ---------- layout ----------
        Vector3 spawn = new Vector3(0, 0, -52f), door = new Vector3(0, 0, 55f);
        Vector2[] memories, fakes = new Vector2[0], towers = new Vector2[0];
        var keepers = new List<KeeperSpec>();
        if (dream == DreamKind.Denial)
        {
            spawn = new Vector3(0, 0, -50f);
            memories = new[] { new Vector2(-32f, -20f), new Vector2(34f, 18f), new Vector2(-14f, 44f) };
            fakes = new[] { new Vector2(22f, -28f), new Vector2(-36f, 12f), new Vector2(6f, 24f), new Vector2(30f, 46f), new Vector2(-28f, 50f), new Vector2(40f, -42f) };
            towers = new[] { new Vector2(-24f, -36f), new Vector2(30f, -4f) };
            keepers.Add(new KeeperSpec(new Vector2(26f, 30f), 4.6f, 18f, 8f, false, false));
            keepers.Add(new KeeperSpec(new Vector2(-30f, 22f), 5.0f, 18f, 8f, false, false));
            keepers.Add(new KeeperSpec(new Vector2(2f, 46f), 5.4f, 18f, 8f, false, false));
            keepers.Add(new KeeperSpec(new Vector2(18f, -22f), 4.2f, 22f, 10f, false, true));   // the hidden one
        }
        else if (dream == DreamKind.Fear)
        {
            memories = new[] { new Vector2(-30f, 2f), new Vector2(28f, -18f), new Vector2(10f, 38f) };
            towers = new[] { new Vector2(-12f, -22f), new Vector2(24f, 22f) };
            keepers.Add(new KeeperSpec(new Vector2(14f, 33f), 7f, 25f, 10f, true, false));      // throws fear shards
            keepers.Add(new KeeperSpec(new Vector2(-24f, 30f), 6.2f, 20f, 10f, false, false));  // cuts you off
        }
        else
        {
            memories = new[] { new Vector2(-22f, -12f), new Vector2(26f, 10f), new Vector2(-10f, 34f) };
            keepers.Add(new KeeperSpec(new Vector2(22f, 26f), 6.5f, 20f, 10f, false, false));
        }

        var clear = new List<Vector3> { new Vector3(spawn.x, spawn.z, 7f) };
        foreach (KeeperSpec k in keepers) clear.Add(new Vector3(k.at.x, k.at.y, 4f));
        foreach (Vector2 m in memories) clear.Add(new Vector3(m.x, m.y, 5f));
        foreach (Vector2 m in fakes) clear.Add(new Vector3(m.x, m.y, 5f));
        foreach (Vector2 t in towers)
        {
            clear.Add(new Vector3(t.x, t.y, 6f));
            clear.Add(new Vector3(t.x - 1.2f, t.y - 11f, 5f));
            clear.Add(new Vector3(t.x - 1.2f, t.y - 20f, 4f));
        }
        if (dream != DreamKind.Denial) clear.Add(new Vector3(door.x, door.z, 7f));
        else clear.Add(new Vector3(0f, 8f, 22f));   // the clearing with the stone ring

        // ---------- environment (active, so the walking map can be built from it) ----------
        Transform env = new GameObject("Environment").transform;
        ForestBuilder.ApplyLighting(th, env);
        ForestBuilder.Build(th, env, s, clear);
        if (dream == DreamKind.Denial) BuildArena(th, env);
        var noWalk = new List<Transform>();
        Material towerWood = Look.Lit(new Color(0.38f, 0.28f, 0.2f), 0.1f), towerDark = Look.Lit(new Color(0.15f, 0.12f, 0.1f), 0.2f);
        foreach (Vector2 t in towers)
        {
            float y = Mathf.Min(ForestBuilder.Height(t.x, t.y), ForestBuilder.Height(t.x - 1.2f, t.y - 20f)) - 0.1f;
            noWalk.Add(LookoutTower.Build(env, new Vector3(t.x, y, t.y), 0f, towerWood, towerDark).transform);
        }
        BakeNavMesh(noWalk);

        // ---------- gameplay (built switched off, wired, then switched on) ----------
        GameObject game = new GameObject("Gameplay");
        game.SetActive(false);
        Transform g = game.transform;
        EnsureEventSystem(g);

        Camera cam = BuildCamera(g, th);
        Hud hud = BuildHud(g);

        WakeUpArt art = WakeUpArt.Get();

        // Player
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.layer = 2; // Ignore Raycast, so the camera never collides with the player
        player.transform.SetParent(g, false);
        player.transform.position = ForestBuilder.Ground(spawn.x, spawn.z) + Vector3.up * 0.1f;
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
        AudioSource heart = player.AddComponent<AudioSource>();
        heart.clip = Resources.Load<AudioClip>("WakeUpAudio/heartbeat");
        heart.loop = true; heart.playOnAwake = false; heart.spatialBlend = 0f;
        if (art != null && art.playerModel != null)   // your player model (Art Slots); otherwise the customised character
            WakeUpArt.Spawn(art.playerModel, player.transform, Vector3.zero, Quaternion.identity, art.playerScale, true, false);
        ThirdPersonDreamController move = player.AddComponent<ThirdPersonDreamController>();
        move.cameraTransform = cam.transform;
        move.cameraCollisionMask = ~(1 << 2);
        PlayerHealth health = player.AddComponent<PlayerHealth>();
        health.healthSlider = hud.healthSlider;
        health.healthText = hud.healthText;
        health.heartbeatSource = heart.clip != null ? heart : null;

        // Keepers
        var built = new List<KeeperChase>();
        KeeperChase hidden = null;
        for (int i = 0; i < keepers.Count; i++)
        {
            KeeperChase k = SpawnKeeper(g, keepers[i], i, spawn, player.transform, hud, art);
            built.Add(k);
            if (keepers[i].hidden) hidden = k;
        }

        // Fear in every dream (and it reacts to every Keeper)
        FearMeter fear = player.AddComponent<FearMeter>();
        fear.proximityRange = 8f;
        fear.calmPerSecond = 4f;
        fear.proximityFearPerSecond = dream == DreamKind.Sadness ? 5f : dream == DreamKind.Fear ? 6f : 3f;

        // Managers
        GameObject managers = new GameObject("DreamManagers");
        managers.transform.SetParent(g, false);

        GameOverManager gameOver = managers.AddComponent<GameOverManager>();
        gameOver.gameOverPanel = hud.gameOverPanel;
        gameOver.deathMessageText = hud.deathMessage;
        gameOver.mainMenuSceneName = "MainMenu";
        health.gameOverManager = gameOver;
        hud.retry.onClick.AddListener(gameOver.Retry);
        hud.gameOverMenu.onClick.AddListener(gameOver.GoToMainMenu);

        PauseMenu pause = managers.AddComponent<PauseMenu>();
        pause.pauseMenuPanel = hud.pausePanel;
        pause.playerMovement = move;
        pause.gameOverManager = gameOver;
        pause.mainMenuSceneName = "MainMenu";
        hud.resume.onClick.AddListener(pause.ResumeGame);
        hud.pauseMenu.onClick.AddListener(pause.GoToMainMenu);
        hud.quit.onClick.AddListener(pause.QuitGame);

        StoryIntroController intro = managers.AddComponent<StoryIntroController>();
        intro.blackScreen = hud.introGroup;
        intro.storyText = hud.introText;
        intro.playerHealthBar = hud.healthRoot;
        intro.playerMovement = move;
        intro.objectiveText = hud.objectiveRoot;
        intro.dreamTitle = Title(dream);
        intro.introLines = IntroLines(dream);

        DreamOneManager manager = managers.AddComponent<DreamOneManager>();
        manager.figuresToRelease = memories.Length;
        manager.objectiveText = hud.objectiveText;
        manager.fadeGroup = hud.fadeGroup;
        manager.missionPassedPanel = hud.missionPanel;
        manager.mainMenuSceneName = "MainMenu";

        if (dream == DreamKind.Denial)
        {
            // Phase 1: real memories among fakes, 4 Keepers. Phase 2 (DenialHunt): the truth.
            manager.objectivePrefix = "Find the REAL memories: ";
            manager.completeMessage = "Something is still hiding...";
            manager.nextSceneName = "";
            manager.returnToMenuDelay = 0f;
            DenialHunt hunt = managers.AddComponent<DenialHunt>();
            hunt.manager = manager;
            hunt.hiddenKeeper = hidden;
            foreach (KeeperChase k in built) if (k != hidden) hunt.shadowKeepers.Add(k);
            hunt.player = player.transform;
            hunt.playerMovement = move;
            hunt.objectiveText = hud.objectiveText;
            hunt.wakeScene = "WakeUp";
            for (int i = 0; i < fakes.Length; i++) BuildFake(g, fakes[i], th.crystal, i);
        }
        else
        {
            GameObject exit = BuildExitLight(g, door);
            manager.exitDoor = exit;
            manager.nextSceneName = dream == DreamKind.Sadness ? "Scene 2" : "Scene 3";
            if (dream == DreamKind.Fear) manager.completeMessage = "Almost there. Find the light.";
            exit.GetComponent<DreamExitDoor>().dreamManager = manager;
        }
        string[] lines = MemoryLines(dream);
        for (int i = 0; i < memories.Length; i++)
            BuildMemory(g, memories[i], th.crystal, lines[i % lines.Length], manager, i);

        // Atmosphere: particles, drifting mist, lightning
        Color moteTint = dream == DreamKind.Denial ? new Color(0.85f, 0.5f, 1f, 0.9f) : new Color(1f, 0.95f, 0.8f, 0.8f);
        ForestBuilder.Particles(th.particles, g, moteTint);
        if (dream == DreamKind.Sadness) ForestBuilder.Particles("motes", g, new Color(1f, 0.95f, 0.75f, 0.6f));
        if (dream == DreamKind.Fear) ForestBuilder.Particles("ash", g, Color.white);
        FogDrift mist = new GameObject("Mist").AddComponent<FogDrift>();
        mist.transform.SetParent(g, false);
        mist.color = new Color(th.fog.r, th.fog.g, th.fog.b, dream == DreamKind.Fear ? 0.22f : 0.16f);
        if (dream == DreamKind.Fear)
        {
            Lightning bolt = managers.AddComponent<Lightning>();
            bolt.sun = RenderSettings.sun;
            CutsceneKit.Loop(managers, "rain", 0.35f);
        }

        game.SetActive(true);
    }

    struct KeeperSpec
    {
        public Vector2 at; public float speed, detect, damage; public bool shards, hidden;
        public KeeperSpec(Vector2 at, float speed, float detect, float damage, bool shards, bool hidden)
        { this.at = at; this.speed = speed; this.detect = detect; this.damage = damage; this.shards = shards; this.hidden = hidden; }
    }

    KeeperChase SpawnKeeper(Transform parent, KeeperSpec spec, int index, Vector3 spawn, Transform player, Hud hud, WakeUpArt art)
    {
        GameObject keeper = new GameObject(spec.hidden ? "Keeper (hidden)" : "Keeper " + (index + 1));
        keeper.transform.SetParent(parent, false);
        Vector3 pos = ForestBuilder.Ground(spec.at.x, spec.at.y);
        keeper.transform.position = pos;
        keeper.transform.rotation = Quaternion.LookRotation(new Vector3(spawn.x - pos.x, 0, spawn.z - pos.z));
        Animator anim = null;
        if (art != null && art.keeperModel != null)   // your Keeper model (Art Slots)
        {
            GameObject model = WakeUpArt.Spawn(art.keeperModel, keeper.transform, Vector3.up * art.keeperHeightOffset, Quaternion.identity, art.keeperScale, true, false);
            anim = model.GetComponentInChildren<Animator>();
            if (art.keeperAnimator != null)
            {
                if (anim == null) anim = model.AddComponent<Animator>();
                anim.runtimeAnimatorController = art.keeperAnimator;
            }
            if (anim != null) anim.applyRootMotion = false;
        }
        else KeeperBody.Build(keeper.transform);
        CapsuleCollider kc = keeper.AddComponent<CapsuleCollider>();
        kc.radius = 0.45f; kc.height = 2.6f; kc.center = new Vector3(0, 1.3f, 0);
        NavMeshAgent agent = keeper.AddComponent<NavMeshAgent>();
        agent.radius = 0.5f; agent.height = 2.6f; agent.acceleration = 14f; agent.angularSpeed = 360f;
        agent.stoppingDistance = 2.5f;
        agent.speed = spec.speed;
        KeeperChase chase = keeper.AddComponent<KeeperChase>();
        chase.player = player;
        chase.detectionRange = spec.detect;
        chase.logStateChanges = false;
        if (anim != null) chase.keeperAnimator = anim;
        KeeperAttack attack = keeper.AddComponent<KeeperAttack>();
        attack.player = player;
        attack.damage = spec.damage;
        attack.damageEffect = hud.damage;
        if (anim != null) attack.keeperAnimator = anim;
        if (spec.shards)
        {
            KeeperShardThrower thrower = keeper.AddComponent<KeeperShardThrower>();
            thrower.throwInterval = 2.6f; thrower.shardSpeed = 14f; thrower.fearPerHit = 20f; thrower.damagePerHit = 5f;
        }
        if (spec.hidden) keeper.AddComponent<HiddenKeeper>();
        return chase;
    }

    static void BuildFake(Transform parent, Vector2 at, Color color, int index)
    {
        GameObject root = new GameObject("Crystal (fake " + (index + 1) + ")");
        root.transform.SetParent(parent, false);
        root.transform.position = ForestBuilder.Ground(at.x, at.y) + Vector3.up * 0.9f;
        Transform cluster = new GameObject("Crystals").transform;
        cluster.SetParent(root.transform, false);
        WakeUpArt art = WakeUpArt.Get();
        Material mat = Look.Glow(color, 2.2f);
        System.Random rng = new System.Random(index * 53 + 11);
        if (art != null && art.crystalModel != null)
            WakeUpArt.Spawn(art.crystalModel, cluster, new Vector3(0, -0.4f, 0), Quaternion.identity, art.crystalScale, true, false);
        else for (int i = 0; i < 6; i++)
        {
            float h = i == 0 ? 1.6f : ForestBuilder.Rand(rng, 0.7f, 1.2f);
            Quaternion tilt = i == 0 ? Quaternion.identity : Quaternion.Euler(ForestBuilder.Rand(rng, 15f, 40f), i * 72f, 0);
            Look.Solid("Crystal", cluster, Look.Crystal(), mat, new Vector3(0, -0.4f, 0), tilt, new Vector3(h * 0.9f, h, h * 0.9f));
        }
        cluster.gameObject.AddComponent<Bob>();
        GameObject lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = Vector3.up * 0.6f;
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point; l.color = color; l.range = 7f; l.intensity = 2.2f;
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true; trigger.radius = 1.8f;
        root.AddComponent<FakeCrystal>();
    }

    void OnDestroy()
    {
        if (navInstance.valid) navInstance.Remove();
    }

    // ---------------- walking map for the Keeper (built at runtime) ----------------

    void BakeNavMesh(List<Transform> notWalkable)
    {
        Physics.SyncTransforms();
        Bounds b = new Bounds(new Vector3(0, 0, 0), new Vector3(ForestBuilder.HalfX * 2 + 6, 40, ForestBuilder.HalfZ * 2 + 6));
        var sources = new List<NavMeshBuildSource>();
        var markups = new List<NavMeshBuildMarkup>();
        if (notWalkable != null)
            foreach (Transform t in notWalkable)   // towers: the Keepers cannot climb them
                markups.Add(new NavMeshBuildMarkup { root = t, ignoreFromBuild = true });
        NavMeshBuilder.CollectSources(b, ~(1 << 2), NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, b, Vector3.zero, Quaternion.identity);
        if (data != null) navInstance = NavMesh.AddNavMeshData(data);
        else Debug.LogWarning("DreamWorld: could not build the walking map for the Keeper.");
    }

    // ---------------- pieces ----------------

    static Camera BuildCamera(Transform parent, DreamTheme th)
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.SetParent(parent, false);
        Camera cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = th.fog;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 260f;
        go.AddComponent<AudioListener>();
        return cam;
    }

    public static void EnsureEventSystem(Transform parent)
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.transform.SetParent(parent, false);
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    static void BuildMemory(Transform parent, Vector2 at, Color color, string line, DreamOneManager manager, int index)
    {
        GameObject root = new GameObject("Memory " + (index + 1));
        root.transform.SetParent(parent, false);
        root.transform.position = ForestBuilder.Ground(at.x, at.y) + Vector3.up * 0.9f;

        Transform cluster = new GameObject("Crystals").transform;
        cluster.SetParent(root.transform, false);
        WakeUpArt art = WakeUpArt.Get();
        Material mat = Look.Glow(color, 2.2f);
        Mesh crystal = Look.Crystal();
        System.Random rng = new System.Random(index * 31 + 5);
        if (art != null && art.crystalModel != null)   // your crystal model (Art Slots)
            WakeUpArt.Spawn(art.crystalModel, cluster, new Vector3(0, -0.4f, 0), Quaternion.identity, art.crystalScale, true, false);
        else for (int i = 0; i < 6; i++)
        {
            float h = i == 0 ? 1.6f : ForestBuilder.Rand(rng, 0.7f, 1.2f);
            Quaternion tilt = i == 0 ? Quaternion.identity : Quaternion.Euler(ForestBuilder.Rand(rng, 15f, 40f), i * 72f, 0);
            Look.Solid("Crystal", cluster, crystal, mat, new Vector3(0, -0.4f, 0), tilt, new Vector3(h * 0.9f, h, h * 0.9f));
        }
        cluster.gameObject.AddComponent<Bob>();

        GameObject lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = Vector3.up * 0.6f;
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point; l.color = color; l.range = 7f; l.intensity = 2.2f;

        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true; trigger.radius = 1.8f;
        root.AddComponent<DreamFigure>();
        MemoryCollectible mem = root.AddComponent<MemoryCollectible>();
        mem.dreamManager = manager;
        mem.memoryLine = line;
    }

    static GameObject BuildExitLight(Transform parent, Vector3 at)
    {
        GameObject root = new GameObject("ExitLight");
        root.transform.SetParent(parent, false);
        root.transform.position = ForestBuilder.Ground(at.x, at.z);
        root.transform.rotation = Quaternion.Euler(0, 180f, 0);

        Material stone = Look.Lit(new Color(0.35f, 0.34f, 0.33f), 0.1f);
        Mesh cube = Look.Primitive(PrimitiveType.Cube);
        Look.Solid("PillarL", root.transform, cube, stone, new Vector3(-1.9f, 2.2f, 0), Quaternion.identity, new Vector3(0.7f, 4.4f, 0.7f));
        Look.Solid("PillarR", root.transform, cube, stone, new Vector3(1.9f, 2.2f, 0), Quaternion.identity, new Vector3(0.7f, 4.4f, 0.7f));
        Look.Solid("Top", root.transform, cube, stone, new Vector3(0, 4.6f, 0), Quaternion.identity, new Vector3(4.6f, 0.6f, 0.8f));

        Material light = Look.Additive(Look.SoftDot(64), new Color(1f, 0.95f, 0.8f, 0.9f));
        Mesh quad = Look.Primitive(PrimitiveType.Quad);
        Look.Solid("Light", root.transform, quad, light, new Vector3(0, 2.2f, 0), Quaternion.identity, new Vector3(4.2f, 5f, 1f));
        Look.Solid("LightBack", root.transform, quad, light, new Vector3(0, 2.2f, 0), Quaternion.Euler(0, 180f, 0), new Vector3(4.2f, 5f, 1f));
        Look.Solid("Beam", root.transform, quad, Look.Additive(Look.Beam(), new Color(1f, 0.95f, 0.85f, 0.5f)),
            new Vector3(0, 18f, 0), Quaternion.identity, new Vector3(3.5f, 36f, 1f)).AddComponent<BeamBillboard>();

        GameObject lg = new GameObject("DoorLight");
        lg.transform.SetParent(root.transform, false);
        lg.transform.localPosition = new Vector3(0, 2.5f, -1.5f);
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.93f, 0.75f); l.range = 14f; l.intensity = 3f;

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.isTrigger = true; box.size = new Vector3(3.6f, 4.4f, 2.5f); box.center = new Vector3(0, 2.2f, 0);
        root.AddComponent<DreamExitDoor>();
        return root;
    }

    static void BuildArena(DreamTheme th, Transform parent)
    {
        Material stone = Look.Lit(new Color(0.28f, 0.25f, 0.30f), 0.15f);
        Material crystal = Look.Glow(th.crystal, 1.6f);
        Vector3 c = new Vector3(0, 0, 8f);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2f / 12f;
            Vector3 p = ForestBuilder.Ground(c.x + Mathf.Cos(a) * 24f, c.z + Mathf.Sin(a) * 24f);
            float h = 3f + (i % 3) * 0.9f;
            GameObject s = Look.Solid("Stone", parent, Look.Primitive(PrimitiveType.Cube), stone,
                p + Vector3.up * h * 0.4f, Quaternion.Euler(Random.Range(-4f, 4f), -a * Mathf.Rad2Deg, Random.Range(-4f, 4f)), new Vector3(1.3f, h, 0.8f));
            s.AddComponent<BoxCollider>();
            if (i % 2 == 0)
            {
                GameObject cr = Look.Solid("FloatingCrystal", parent, Look.Crystal(), crystal,
                    p + Vector3.up * (h + 1.4f), Quaternion.Euler(0, i * 30f, 0), new Vector3(0.9f, 1.3f, 0.9f));
                cr.AddComponent<Bob>().spin = 35f;
            }
        }
        GameObject glow = new GameObject("ArenaGlow");
        glow.transform.SetParent(parent, false);
        glow.transform.position = ForestBuilder.Ground(c.x, c.z) + Vector3.up * 8f;
        Light l = glow.AddComponent<Light>();
        l.type = LightType.Point; l.color = th.crystal; l.range = 30f; l.intensity = 1.2f;
        glow.AddComponent<LightPulse>();
    }

    // ---------------- text from the original scenes ----------------

    static string Title(DreamKind d)
    {
        return d == DreamKind.Sadness ? "DREAM I  ·  SADNESS" : d == DreamKind.Fear ? "DREAM II  ·  FEAR" : "DREAM III  ·  DENIAL";
    }

    static string[] IntroLines(DreamKind d)
    {
        switch (d)
        {
            case DreamKind.Fear:
                return new[] { "Not again...", "My chest is tight. Something is coming.", "Every deadline, every voice... they followed me here.", "Keep moving. Don't let it catch you." };
            case DreamKind.Denial:
                return new[] { "The last dream.", "It's waiting for me. I can feel it.", "No more running.", "This time, I face it." };
            default:
                return new[] { "Where... am I?", "Why does this place feel so familiar?", "I need to find a way out...", "Wait... who's there?" };
        }
    }

    static string[] MemoryLines(DreamKind d)
    {
        if (d == DreamKind.Denial)
            return new[] { "He stopped answering. It was easier than explaining.", "\"We just want you to be happy.\" He smiled. He didn't feel it.", "One night he turned off his phone, and never turned it back on." };
        if (d == DreamKind.Fear)
            return new[] { "What if they find out you're not enough?", "Deadlines stacked like walls. He couldn't breathe between them.", "\"You can't fail. Everyone is counting on you.\"" };
        return new[] { "Everyone said he was doing great. He felt like he was disappearing.", "Dinner alone again. His phone lit up. He let it ring.", "\"I'm fine.\" He said it so often he almost believed it." };
    }

    // ---------------- HUD, Game Over, Pause, intro (matches the original layout) ----------------

    class Hud
    {
        public Slider healthSlider; public TextMeshProUGUI healthText; public GameObject healthRoot;
        public TextMeshProUGUI objectiveText; public GameObject objectiveRoot;
        public DamageScreenEffect damage;
        public GameObject gameOverPanel; public TextMeshProUGUI deathMessage; public Button retry, gameOverMenu;
        public GameObject pausePanel; public Button resume, pauseMenu, quit;
        public GameObject missionPanel;
        public CanvasGroup fadeGroup, introGroup; public TMP_Text introText;
    }

    static Hud BuildHud(Transform parent)
    {
        Hud h = new Hud();
        Canvas hud = RuntimeUI.CreateCanvas("HUD", 10);
        hud.transform.SetParent(parent, false);

        // Objective, top-left
        RectTransform obj = RuntimeUI.Rect("ObjectiveBox", hud.transform);
        RuntimeUI.Place(obj, new Vector2(0, 1), new Vector2(40, -36), new Vector2(860, 64));
        Image objBg = obj.gameObject.AddComponent<Image>();
        objBg.color = new Color(0, 0, 0, 0.4f); objBg.raycastTarget = false;
        h.objectiveText = RuntimeUI.Text("ObjectiveText", obj, "", 30, Color.white, TextAlignmentOptions.MidlineLeft);
        RuntimeUI.Stretch(h.objectiveText.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 0), new Vector2(-16, 0));
        h.objectiveRoot = obj.gameObject;

        // Health bar, top-right (the fear bar appears right under it)
        RectTransform hp = RuntimeUI.Rect("HealthBar", hud.transform);
        RuntimeUI.Place(hp, new Vector2(1, 1), new Vector2(-100, -84), new Vector2(250, 22));
        Image back = RuntimeUI.Box("Back", hp, new Color(0, 0, 0, 0.55f)); RuntimeUI.Fill(back.rectTransform);
        RectTransform area = RuntimeUI.Rect("Fill Area", hp); RuntimeUI.Fill(area);
        Image fill = RuntimeUI.Box("Fill", area, new Color(0.92f, 0.92f, 0.92f, 1f)); RuntimeUI.Fill(fill.rectTransform);
        Slider slider = hp.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform; slider.interactable = false; slider.transition = Selectable.Transition.None;
        slider.minValue = 0; slider.maxValue = 100; slider.value = 100;
        TextMeshProUGUI label = RuntimeUI.Text("Label", hp, "HEALTH", 24, Color.white, TextAlignmentOptions.Right);
        RuntimeUI.Stretch(label.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(-120, -4), new Vector2(-10, 4));
        h.healthText = RuntimeUI.Text("Value", hp, "100 / 100", 17, new Color(0.1f, 0.1f, 0.1f), TextAlignmentOptions.Center);
        RuntimeUI.Fill(h.healthText.rectTransform);
        h.healthSlider = slider; h.healthRoot = hp.gameObject;

        // Red damage flash
        Image dmg = RuntimeUI.Box("DamageScreen", hud.transform, new Color(0.8f, 0f, 0f, 0f));
        RuntimeUI.Fill(dmg.rectTransform);
        h.damage = dmg.gameObject.AddComponent<DamageScreenEffect>();
        h.damage.damageImage = dmg;

        // Overlay: fade + intro
        Canvas overlay = RuntimeUI.CreateCanvas("Overlay", 35);
        overlay.transform.SetParent(parent, false);
        Image fade = RuntimeUI.Box("Fade", overlay.transform, Color.black); RuntimeUI.Fill(fade.rectTransform);
        h.fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
        h.fadeGroup.alpha = 0f; h.fadeGroup.blocksRaycasts = false;
        Image black = RuntimeUI.Box("IntroBlack", overlay.transform, Color.black); RuntimeUI.Fill(black.rectTransform);
        h.introGroup = black.gameObject.AddComponent<CanvasGroup>();
        h.introGroup.alpha = 1f; h.introGroup.blocksRaycasts = false;
        TextMeshProUGUI story = RuntimeUI.Text("StoryText", black.transform, "", 46, new Color(0.92f, 0.92f, 0.95f), TextAlignmentOptions.Center);
        story.fontStyle = FontStyles.Italic;
        RuntimeUI.Stretch(story.rectTransform, Vector2.zero, Vector2.one, new Vector2(200, 0), new Vector2(-200, 0));
        h.introText = story;

        // Menus: Game Over (red, like the original) and Pause
        Canvas menus = RuntimeUI.CreateCanvas("Menus", 40);
        menus.transform.SetParent(parent, false);
        Color pale = new Color(0.88f, 0.95f, 0.92f, 1f), dark = new Color(0.15f, 0.1f, 0.1f, 1f);

        Image go = RuntimeUI.Box("GameOverPanel", menus.transform, new Color(0.6f, 0.04f, 0.06f, 0.55f), true);
        RuntimeUI.Fill(go.rectTransform);
        h.deathMessage = RuntimeUI.Text("DeathMessage", go.transform, "", 54, new Color(1f, 0.9f, 0.9f), TextAlignmentOptions.Center);
        h.deathMessage.fontStyle = FontStyles.Bold;
        RuntimeUI.Place(h.deathMessage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1400, 180));
        h.retry = MenuButton("RETRY", go.transform, new Vector2(0, -10), pale, dark);
        h.gameOverMenu = MenuButton("MAIN MENU", go.transform, new Vector2(0, -90), pale, dark);
        h.gameOverPanel = go.gameObject;
        go.gameObject.SetActive(false);

        Image pp = RuntimeUI.Box("PausePanel", menus.transform, new Color(0.02f, 0.03f, 0.06f, 0.75f), true);
        RuntimeUI.Fill(pp.rectTransform);
        TextMeshProUGUI paused = RuntimeUI.Text("Title", pp.transform, "PAUSED", 80, Color.white, TextAlignmentOptions.Center);
        RuntimeUI.Place(paused.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(900, 120));
        h.resume = MenuButton("RESUME", pp.transform, new Vector2(0, 30), pale, dark);
        h.pauseMenu = MenuButton("MAIN MENU", pp.transform, new Vector2(0, -50), pale, dark);
        h.quit = MenuButton("QUIT", pp.transform, new Vector2(0, -130), pale, dark);
        h.pausePanel = pp.gameObject;
        pp.gameObject.SetActive(false);

        Image mp = RuntimeUI.Box("MissionPassedPanel", menus.transform, new Color(0, 0, 0, 0.6f));
        RuntimeUI.Fill(mp.rectTransform);
        TextMeshProUGUI mpt = RuntimeUI.Text("Text", mp.transform, "YOU FOUND THE LIGHT", 64, Color.white, TextAlignmentOptions.Center);
        RuntimeUI.Fill(mpt.rectTransform);
        h.missionPanel = mp.gameObject;
        mp.gameObject.SetActive(false);
        return h;
    }

    static Button MenuButton(string text, Transform parent, Vector2 pos, Color bg, Color fg)
    {
        Button b = RuntimeUI.Button(text, parent, bg, null, 30);
        RuntimeUI.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), pos, new Vector2(320, 62));
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
        if (t != null) t.color = fg;
        return b;
    }
}
