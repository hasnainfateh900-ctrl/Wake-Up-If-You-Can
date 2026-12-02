using System.Collections.Generic;
using UnityEngine;

public enum DreamKind { Sadness, Fear, Denial }

// STANDALONE. The look of each dream: fog, light, ground, trees, undergrowth, particles.
public class DreamTheme
{
    public Color fog, ambient, sun;
    public float fogDensity, sunIntensity;
    public Vector3 sunEuler;
    public Color groundBase, groundDark, groundSpeck;
    public Color barkLight, barkDark; public float barkMarks;
    public Color canopy; public bool deadTrees; public float pineChance;
    public Color[] bushes;
    public Color accent;            // a few bright plants (yellow leaves in Dream I)
    public int treesInside, treesBorder, bushCount, rockCount;
    public bool lightShafts; public Color shaftColor;
    public string particles;        // "leaves", "ash", "motes"
    public Color crystal;

    public static DreamTheme For(DreamKind kind)
    {
        switch (kind)
        {
            case DreamKind.Fear:
                return new DreamTheme
                {
                    fog = new Color(0.46f, 0.53f, 0.62f), fogDensity = 0.045f,
                    ambient = new Color(0.30f, 0.33f, 0.40f),
                    sun = new Color(0.70f, 0.80f, 1.00f), sunIntensity = 0.6f, sunEuler = new Vector3(28, 150, 0),
                    groundBase = new Color(0.30f, 0.30f, 0.33f), groundDark = new Color(0.15f, 0.15f, 0.18f), groundSpeck = new Color(0.45f, 0.50f, 0.60f),
                    barkLight = new Color(0.32f, 0.30f, 0.30f), barkDark = new Color(0.10f, 0.10f, 0.10f), barkMarks = 0.3f,
                    deadTrees = true, pineChance = 0f,
                    bushes = new[] { new Color(0.22f, 0.25f, 0.30f), new Color(0.28f, 0.22f, 0.26f), new Color(0.18f, 0.20f, 0.20f) },
                    accent = new Color(0.35f, 0.40f, 0.50f),
                    treesInside = 150, treesBorder = 240, bushCount = 1100, rockCount = 40,
                    lightShafts = false, particles = "rain",
                    crystal = new Color(0.60f, 0.25f, 1.00f)
                };
            case DreamKind.Denial:
                return new DreamTheme
                {
                    fog = new Color(0.36f, 0.24f, 0.46f), fogDensity = 0.035f,
                    ambient = new Color(0.36f, 0.28f, 0.44f),
                    sun = new Color(0.90f, 0.60f, 1.00f), sunIntensity = 0.75f, sunEuler = new Vector3(22, -30, 0),
                    groundBase = new Color(0.30f, 0.20f, 0.30f), groundDark = new Color(0.15f, 0.10f, 0.17f), groundSpeck = new Color(0.70f, 0.30f, 0.90f),
                    barkLight = new Color(0.25f, 0.20f, 0.28f), barkDark = new Color(0.08f, 0.06f, 0.10f), barkMarks = 0.5f,
                    canopy = new Color(0.20f, 0.12f, 0.25f), deadTrees = false, pineChance = 0.1f,
                    bushes = new[] { new Color(0.35f, 0.15f, 0.40f), new Color(0.25f, 0.12f, 0.25f), new Color(0.40f, 0.20f, 0.30f) },
                    accent = new Color(0.75f, 0.35f, 0.95f),
                    treesInside = 120, treesBorder = 240, bushCount = 900, rockCount = 20,
                    lightShafts = true, shaftColor = new Color(0.55f, 0.35f, 0.75f, 0.25f), particles = "motes",
                    crystal = new Color(0.80f, 0.20f, 1.00f)
                };
            default: // Sadness: the original misty forest
                return new DreamTheme
                {
                    fog = new Color(0.82f, 0.80f, 0.76f), fogDensity = 0.03f,
                    ambient = new Color(0.55f, 0.55f, 0.55f),
                    sun = new Color(1.00f, 0.86f, 0.66f), sunIntensity = 1.45f, sunEuler = new Vector3(28, -40, 0),
                    groundBase = new Color(0.55f, 0.28f, 0.18f), groundDark = new Color(0.32f, 0.16f, 0.12f), groundSpeck = new Color(0.75f, 0.60f, 0.30f),
                    barkLight = new Color(0.78f, 0.76f, 0.72f), barkDark = new Color(0.18f, 0.17f, 0.16f), barkMarks = 1f,
                    canopy = new Color(0.22f, 0.32f, 0.18f), deadTrees = false, pineChance = 0.15f,
                    bushes = new[] { new Color(0.42f, 0.16f, 0.28f), new Color(0.55f, 0.25f, 0.18f), new Color(0.45f, 0.42f, 0.18f) },
                    accent = new Color(0.85f, 0.75f, 0.20f),
                    treesInside = 170, treesBorder = 260, bushCount = 1600, rockCount = 25,
                    lightShafts = true, shaftColor = new Color(1.00f, 0.95f, 0.80f, 0.35f), particles = "leaves",
                    crystal = new Color(0.80f, 0.15f, 0.95f)
                };
        }
    }
}

// STANDALONE. Builds the forest for a dream: lighting, ground, trees, plants, rocks,
// light shafts, invisible boundary walls. Trunks and rocks get colliders so the player
// and the Keeper walk around them.
public static class ForestBuilder
{
    public const float HalfX = 50f, HalfZ = 62f, Border = 18f;

    public static float Height(float x, float z)
    {
        return (Mathf.PerlinNoise(x * 0.02f + 11f, z * 0.02f + 7f) - 0.5f) * 3f
             + (Mathf.PerlinNoise(x * 0.07f + 50f, z * 0.07f) - 0.5f) * 0.6f;
    }

    public static Vector3 Ground(float x, float z) { return new Vector3(x, Height(x, z), z); }

    public static void ApplyLighting(DreamTheme th, Transform parent)
    {
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = th.fog;
        RenderSettings.fogDensity = th.fogDensity;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = th.ambient;

        GameObject sun = new GameObject("Sun");
        sun.transform.SetParent(parent, false);
        sun.transform.rotation = Quaternion.Euler(th.sunEuler);
        Light l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = th.sun;
        l.intensity = th.sunIntensity;
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.7f;
        RenderSettings.sun = l;
    }

    // clearSpots: (x, z, radius) where no trees/rocks are placed.
    public static void Build(DreamTheme th, Transform root, int seed, List<Vector3> clearSpots)
    {
        System.Random rng = new System.Random(seed);
        BuildGround(th, root, seed);
        BuildWalls(root);

        // ---------------- trees ----------------
        Material barkMat = Look.Lit(Color.white, 0.05f, Look.BarkTexture(th.barkLight, th.barkDark, th.barkMarks, seed));
        barkMat.SetTextureScale(barkMat.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex", new Vector2(1f, 5f));
        Material canopyMat = Look.Lit(th.canopy, 0.05f);
        Material pineMat = Look.Lit(th.canopy * 0.7f + new Color(0, 0.04f, 0.02f), 0.05f);

        var trunks = new List<CombineInstance>();
        var leaves = new List<CombineInstance>();
        var pines = new List<CombineInstance>();
        Transform colliders = new GameObject("TreeColliders").transform;
        colliders.SetParent(root, false);

        var placed = new List<Vector2>();
        WakeUpArt art = WakeUpArt.Get();
        GameObject[] treeModels = art != null && WakeUpArt.Has(art.treeModels) ? art.treeModels : null;
        Vector2 treeScale = art != null ? art.treeScaleRange : Vector2.one;
        PlaceTrees(th.treesInside, true, th, rng, clearSpots, placed, trunks, leaves, pines, colliders, treeModels, treeScale);
        PlaceTrees(th.treesBorder, false, th, rng, clearSpots, placed, trunks, leaves, pines, colliders, treeModels, treeScale);

        if (trunks.Count > 0) Look.Combine("Trunks", root, trunks, barkMat);
        if (leaves.Count > 0) Look.Combine("Canopy", root, leaves, canopyMat);
        if (pines.Count > 0) Look.Combine("Pines", root, pines, pineMat);

        // ---------------- undergrowth (no colliders: you walk through it) ----------------
        var bushLists = new List<CombineInstance>[th.bushes.Length + 1];
        for (int i = 0; i < bushLists.Length; i++) bushLists[i] = new List<CombineInstance>();
        float hx = HalfX + Border * 0.6f, hz = HalfZ + Border * 0.6f;
        for (int i = 0; i < th.bushCount; i++)
        {
            float x = Rand(rng, -hx, hx), z = Rand(rng, -hz, hz);
            bool accent = rng.NextDouble() < 0.06;
            int list = accent ? th.bushes.Length : rng.Next(th.bushes.Length);
            float w = Rand(rng, 0.5f, 1.5f) * (accent ? 0.6f : 1f);
            float h = w * Rand(rng, 0.35f, 0.7f);
            Mesh blob = Look.Blob(rng.Next(6));
            bushLists[list].Add(Look.Part(blob, Ground(x, z) + Vector3.up * h * 0.2f,
                Quaternion.Euler(0, Rand(rng, 0, 360), 0), new Vector3(w, h, w * Rand(rng, 0.8f, 1.2f))));
        }
        for (int i = 0; i < th.bushes.Length; i++)
            if (bushLists[i].Count > 0) Look.Combine("Plants" + i, root, bushLists[i], Look.Lit(th.bushes[i], 0.05f), false);
        if (art != null && WakeUpArt.Has(art.plantModels))   // your own plants (Art Slots), on top of the simple ones
        {
            Transform plants = new GameObject("YourPlants").transform;
            plants.SetParent(root, false);
            for (int i = 0; i < th.bushCount / 3; i++)
            {
                float x = Rand(rng, -hx, hx), z = Rand(rng, -hz, hz);
                WakeUpArt.Spawn(WakeUpArt.Pick(art.plantModels, rng), plants, Ground(x, z), Quaternion.Euler(0, Rand(rng, 0, 360), 0),
                    Rand(rng, art.plantScaleRange.x, art.plantScaleRange.y), true);
            }
        }
        if (bushLists[th.bushes.Length].Count > 0) Look.Combine("PlantsAccent", root, bushLists[th.bushes.Length], Look.Lit(th.accent, 0.1f), false);

        // ---------------- rocks ----------------
        Material rockMat = Look.Lit(Color.Lerp(th.groundDark, new Color(0.45f, 0.45f, 0.45f), 0.6f), 0.15f);
        var rocks = new List<CombineInstance>();
        for (int i = 0; i < th.rockCount; i++)
        {
            float x = Rand(rng, -HalfX + 3, HalfX - 3), z = Rand(rng, -HalfZ + 3, HalfZ - 3);
            if (InClear(x, z, clearSpots, 3f)) continue;
            float s = Rand(rng, 0.8f, 2.4f);
            Vector3 p = Ground(x, z);
            rocks.Add(Look.Part(Look.Blob(rng.Next(6) + 10), p, Quaternion.Euler(Rand(rng, 0, 30), Rand(rng, 0, 360), 0), new Vector3(s, s * 0.7f, s * Rand(rng, 0.8f, 1.3f))));
            GameObject c = new GameObject("RockCollider");
            c.transform.SetParent(colliders, false);
            c.transform.position = p;
            c.AddComponent<SphereCollider>().radius = s * 0.42f;
        }
        if (rocks.Count > 0) Look.Combine("Rocks", root, rocks, rockMat);

        // ---------------- light shafts ----------------
        if (th.lightShafts)
        {
            Material beam = Look.Additive(Look.Beam(), th.shaftColor);
            Vector3 sunDir = -(Quaternion.Euler(th.sunEuler) * Vector3.forward);
            Vector3 beamAxis = Vector3.Slerp(Vector3.up, sunDir.normalized, 0.45f).normalized;
            for (int i = 0; i < 22; i++)
            {
                float x = Rand(rng, -HalfX, HalfX), z = Rand(rng, -HalfZ, HalfZ);
                GameObject q = Look.Solid("LightShaft", root, Look.Primitive(PrimitiveType.Quad), beam,
                    Ground(x, z) + beamAxis * 14f, Quaternion.identity, new Vector3(Rand(rng, 2.5f, 5f), 32f, 1f));
                q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                q.AddComponent<BeamBillboard>().axis = beamAxis;
            }
        }
    }

    static void PlaceTrees(int count, bool inside, DreamTheme th, System.Random rng, List<Vector3> clear,
        List<Vector2> placed, List<CombineInstance> trunks, List<CombineInstance> leaves, List<CombineInstance> pines, Transform colliders,
        GameObject[] models, Vector2 modelScale)
    {
        Mesh cyl = Look.Primitive(PrimitiveType.Cylinder);
        Mesh cone = Look.Cone(9);
        int made = 0, tries = 0;
        while (made < count && tries < count * 25)
        {
            tries++;
            float x, z;
            if (inside) { x = Rand(rng, -HalfX + 1, HalfX - 1); z = Rand(rng, -HalfZ + 1, HalfZ - 1); }
            else
            {
                x = Rand(rng, -HalfX - Border, HalfX + Border); z = Rand(rng, -HalfZ - Border, HalfZ + Border);
                if (Mathf.Abs(x) < HalfX + 1 && Mathf.Abs(z) < HalfZ + 1) continue;
            }
            if (inside && InClear(x, z, clear, 0f)) continue;
            float minGap = inside ? 4.2f : 2.6f;
            bool tooClose = false;
            foreach (Vector2 p in placed) if ((p.x - x) * (p.x - x) + (p.y - z) * (p.y - z) < minGap * minGap) { tooClose = true; break; }
            if (tooClose) continue;
            placed.Add(new Vector2(x, z));
            made++;

            Vector3 basePos = Ground(x, z) - Vector3.up * 0.3f;

            if (models != null)   // your own tree models (Art Slots)
            {
                GameObject prefab = WakeUpArt.Pick(models, rng);
                GameObject tree = WakeUpArt.Spawn(prefab, colliders, Ground(x, z), Quaternion.Euler(0, Rand(rng, 0, 360), 0),
                    Rand(rng, modelScale.x, modelScale.y), !inside);
                if (inside && tree.GetComponentInChildren<Collider>() == null)
                {
                    CapsuleCollider tc = tree.AddComponent<CapsuleCollider>();
                    tc.radius = 0.4f; tc.height = 6f; tc.center = new Vector3(0, 3f, 0);
                }
                continue;
            }

            bool pine = rng.NextDouble() < th.pineChance;
            float h = pine ? Rand(rng, 9f, 15f) : Rand(rng, 15f, 24f);
            float r = pine ? Rand(rng, 0.18f, 0.28f) : Rand(rng, 0.17f, 0.33f);
            Quaternion lean = Quaternion.Euler(Rand(rng, -3f, 3f), Rand(rng, 0, 360), Rand(rng, -3f, 3f));
            trunks.Add(Look.Part(cyl, basePos + lean * Vector3.up * h * 0.5f, lean, new Vector3(r * 2, h * 0.5f, r * 2)));

            if (pine)
            {
                for (int k = 0; k < 5; k++)
                {
                    float y = 2.2f + k * (h - 3f) / 5f, w = Mathf.Lerp(4.2f, 1.4f, k / 4f);
                    pines.Add(Look.Part(cone, basePos + lean * Vector3.up * y, lean, new Vector3(w, 3.2f, w)));
                }
            }
            else if (th.deadTrees)
            {
                int branches = 3 + rng.Next(3);
                for (int k = 0; k < branches; k++)
                {
                    float y = h * Rand(rng, 0.45f, 0.9f), len = Rand(rng, 2f, 4.5f);
                    Quaternion dir = lean * Quaternion.Euler(0, Rand(rng, 0, 360), 0) * Quaternion.Euler(Rand(rng, 35f, 65f), 0, 0);
                    Vector3 start = basePos + lean * Vector3.up * y;
                    trunks.Add(Look.Part(cyl, start + dir * Vector3.up * len * 0.5f, dir, new Vector3(r * 0.7f, len * 0.5f, r * 0.7f)));
                }
            }
            else
            {
                int puffs = 3 + rng.Next(3);
                for (int k = 0; k < puffs; k++)
                {
                    float y = h * Rand(rng, 0.7f, 1.0f);
                    Vector3 off = new Vector3(Rand(rng, -1.6f, 1.6f), 0, Rand(rng, -1.6f, 1.6f));
                    float s = Rand(rng, 2.5f, 4.5f);
                    leaves.Add(Look.Part(Look.Blob(rng.Next(6) + 20), basePos + lean * Vector3.up * y + off,
                        Quaternion.Euler(0, Rand(rng, 0, 360), 0), new Vector3(s, s * 0.6f, s)));
                }
            }

            if (inside)
            {
                GameObject c = new GameObject("Trunk");
                c.transform.SetParent(colliders, false);
                c.transform.position = basePos;
                CapsuleCollider cap = c.AddComponent<CapsuleCollider>();
                cap.radius = r + 0.08f;
                cap.height = 6f;
                cap.center = new Vector3(0, 3f, 0);
            }
        }
    }

    static void BuildGround(DreamTheme th, Transform root, int seed)
    {
        const int Res = 90;
        float sx = HalfX + Border + 25f, sz = HalfZ + Border + 25f;
        var v = new Vector3[(Res + 1) * (Res + 1)];
        var uv = new Vector2[v.Length];
        var tri = new int[Res * Res * 6];
        for (int j = 0; j <= Res; j++)
            for (int i = 0; i <= Res; i++)
            {
                float x = Mathf.Lerp(-sx, sx, i / (float)Res), z = Mathf.Lerp(-sz, sz, j / (float)Res);
                v[j * (Res + 1) + i] = Ground(x, z);
                uv[j * (Res + 1) + i] = new Vector2(x / 6f, z / 6f);
            }
        int t = 0;
        for (int j = 0; j < Res; j++)
            for (int i = 0; i < Res; i++)
            {
                int a = j * (Res + 1) + i, b = a + 1, c = a + Res + 1, d = c + 1;
                tri[t++] = a; tri[t++] = c; tri[t++] = b;
                tri[t++] = b; tri[t++] = c; tri[t++] = d;
            }
        Mesh m = new Mesh();
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices = v; m.uv = uv; m.triangles = tri;
        m.RecalculateNormals(); m.RecalculateBounds();

        GameObject g = new GameObject("Ground");
        g.transform.SetParent(root, false);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        WakeUpArt art = WakeUpArt.Get();
        Material groundMat;
        if (art != null && art.groundTexture != null)   // your own ground texture (Art Slots), tinted per dream
        {
            Color tint = Color.Lerp(Color.white, th.groundBase * 1.6f, th.particles == "leaves" ? 0f : 0.55f);
            groundMat = Look.Lit(tint, 0.05f, art.groundTexture, art.groundTiling);
        }
        else groundMat = Look.Lit(Color.white, 0.05f, Look.GroundTexture(th.groundBase, th.groundDark, th.groundSpeck, seed));
        g.AddComponent<MeshRenderer>().sharedMaterial = groundMat;
        g.AddComponent<MeshCollider>().sharedMesh = m;
    }

    static void BuildWalls(Transform root)
    {
        Transform walls = new GameObject("Boundary").transform;
        walls.SetParent(root, false);
        Wall(walls, new Vector3(0, 5, HalfZ + 1), new Vector3(HalfX * 2 + 4, 20, 2));
        Wall(walls, new Vector3(0, 5, -HalfZ - 1), new Vector3(HalfX * 2 + 4, 20, 2));
        Wall(walls, new Vector3(HalfX + 1, 5, 0), new Vector3(2, 20, HalfZ * 2 + 4));
        Wall(walls, new Vector3(-HalfX - 1, 5, 0), new Vector3(2, 20, HalfZ * 2 + 4));
    }

    static void Wall(Transform parent, Vector3 pos, Vector3 size)
    {
        GameObject w = new GameObject("Wall");
        w.transform.SetParent(parent, false);
        w.transform.position = pos;
        w.AddComponent<BoxCollider>().size = size;
    }

    public static bool InClear(float x, float z, List<Vector3> clear, float extra)
    {
        if (clear == null) return false;
        foreach (Vector3 c in clear)
            if ((c.x - x) * (c.x - x) + (c.y - z) * (c.y - z) < (c.z + extra) * (c.z + extra)) return true;
        return false;
    }

    public static float Rand(System.Random rng, float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

    // ---------------- particles ----------------

    public static ParticleSystem Particles(string kind, Transform parent, Color tint)
    {
        GameObject go = new GameObject("Particles_" + kind);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;
        var emission = ps.emission;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        var noise = ps.noise;
        noise.enabled = true;
        var rot = ps.rotationOverLifetime;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col.color = fade;

        Texture2D tex;
        switch (kind)
        {
            case "leaves":
                tex = Look.Leaf();
                main.startLifetime = 9f; main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.55f, 0.15f), new Color(0.85f, 0.75f, 0.2f));
                main.gravityModifier = 0.03f;
                emission.rateOverTime = 55f;
                shape.position = new Vector3(0, 10f, 0); shape.scale = new Vector3(36f, 1f, 36f);
                noise.strength = 1.6f; noise.frequency = 0.35f; noise.scrollSpeed = 0.4f;
                rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
                break;
            case "ash":
                tex = Look.SoftDot(16);
                main.startLifetime = 10f; main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
                main.startColor = new Color(0.85f, 0.88f, 0.95f, 0.8f);
                main.gravityModifier = 0.015f;
                emission.rateOverTime = 70f;
                shape.position = new Vector3(0, 8f, 0); shape.scale = new Vector3(34f, 2f, 34f);
                noise.strength = 0.5f; noise.frequency = 0.4f;
                break;
            case "rain":
                tex = Look.SoftDot(16);
                main.startLifetime = 1.1f; main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
                main.startColor = new Color(0.75f, 0.82f, 0.95f, 0.55f);
                main.maxParticles = 2500;
                emission.rateOverTime = 900f;
                shape.position = new Vector3(0, 14f, 0); shape.scale = new Vector3(40f, 1f, 40f);
                noise.enabled = false;
                var vel = ps.velocityOverLifetime;
                vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(1.5f, 2.5f); vel.y = new ParticleSystem.MinMaxCurve(-24f, -20f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                break;
            default: // motes: glowing specks floating up
                tex = Look.SoftDot(32);
                main.startLifetime = 7f; main.startSpeed = 0.25f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                main.startColor = tint;
                main.gravityModifier = -0.02f;
                emission.rateOverTime = 75f;
                shape.position = new Vector3(0, 1f, 0); shape.scale = new Vector3(30f, 2f, 30f);
                noise.strength = 0.4f; noise.frequency = 0.5f;
                break;
        }
        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = Look.Sprite(tex);
        if (kind == "rain") { pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = 0.05f; pr.lengthScale = 1f; }
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<FollowCameraFlat>();
        ps.Play();
        return ps;
    }
}
