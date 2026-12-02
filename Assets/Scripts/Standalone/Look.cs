using System.Collections.Generic;
using UnityEngine;

// STANDALONE. Materials, procedural textures and simple meshes used to build the dreams
// in code, so the game runs in an empty project with no imported art.
// Works in URP (Universal 3D template) and falls back to the built-in pipeline shaders.
public static class Look
{
    static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

    // ---------------- materials ----------------

    public static Material Lit(Color color, float smoothness = 0.1f, Texture tex = null, float tiling = 1f)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh);
        m.enableInstancing = true;
        SetColor(m, color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (tex != null)
        {
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * tiling); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", Vector2.one * tiling); }
        }
        return m;
    }

    public static Material Glow(Color color, float intensity)
    {
        Material m = Lit(color, 0.85f);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    // Soft additive glow (light shafts, door light). Unlit, works in URP and built-in.
    public static Material Additive(Texture tex, Color tint)
    {
        Shader sh = Shader.Find("Legacy Shaders/Particles/Additive");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        if (tex != null) m.mainTexture = tex;
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        return m;
    }

    // Alpha-blended unlit, used for particles (leaves, ash, motes).
    public static Material Sprite(Texture tex)
    {
        Shader sh = Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        if (tex != null) m.mainTexture = tex;
        return m;
    }

    public static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    // ---------------- textures ----------------

    public static Texture2D GroundTexture(Color baseCol, Color darkCol, Color speckCol, int seed)
    {
        const int N = 256;
        Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        System.Random rng = new System.Random(seed);
        float ox = rng.Next(1000), oy = rng.Next(1000);
        Color[] px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // tileable noise by sampling a torus-like pattern
                float u = x / (float)N, v = y / (float)N;
                float n = Tile(u, v, 4f, ox, oy) * 0.6f + Tile(u, v, 16f, ox + 7, oy + 3) * 0.4f;
                Color c = Color.Lerp(darkCol, baseCol, Mathf.SmoothStep(0.25f, 0.75f, n));
                if (rng.NextDouble() < 0.012) c = Color.Lerp(c, speckCol, 0.8f);
                px[y * N + x] = c;
            }
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    static float Tile(float u, float v, float freq, float ox, float oy)
    {
        float a = Mathf.PerlinNoise(ox + u * freq, oy + v * freq);
        float b = Mathf.PerlinNoise(ox + (u - 1f) * freq, oy + v * freq);
        float c = Mathf.PerlinNoise(ox + u * freq, oy + (v - 1f) * freq);
        float d = Mathf.PerlinNoise(ox + (u - 1f) * freq, oy + (v - 1f) * freq);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }

    // Pale bark with dark horizontal marks, like the birch-like trunks in the original forest.
    public static Texture2D BarkTexture(Color light, Color dark, float markAmount, int seed)
    {
        const int W = 64, H = 256;
        Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        System.Random rng = new System.Random(seed);
        Color[] px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                px[y * W + x] = Color.Lerp(light, dark, Mathf.PerlinNoise(x * 0.3f, y * 0.05f) * 0.35f);
        int marks = (int)(40 * markAmount);
        for (int i = 0; i < marks; i++)
        {
            int y0 = rng.Next(H), x0 = rng.Next(W), len = 6 + rng.Next(20), th = 1 + rng.Next(3);
            for (int dy = 0; dy < th; dy++)
                for (int dx = 0; dx < len; dx++)
                    px[((y0 + dy) % H) * W + (x0 + dx) % W] = dark;
        }
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    public static Texture2D SoftDot(int size = 64)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * size + x] = new Color(1, 1, 1, a * a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    public static Texture2D Leaf(int size = 32)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float e = dx * dx / 0.25f + dy * dy;      // narrow ellipse
                px[y * size + x] = new Color(1, 1, 1, e < 1f ? 1f : 0f);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    // Vertical beam: bright in the middle, fading to the sides and the ends.
    public static Texture2D Beam(int w = 32, int h = 128)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float sx = 1f - Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                float sy = Mathf.Sin((y + 0.5f) / h * Mathf.PI);
                float a = sx * sx * sy;
                px[y * w + x] = new Color(a, a, a, a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    public static UnityEngine.Sprite VignetteSprite()
    {
        const int N = 128;
        Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.41f;
                px[y * N + x] = new Color(0, 0, 0, Mathf.SmoothStep(0.35f, 1f, d));
            }
        t.SetPixels(px);
        t.Apply();
        return UnityEngine.Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
    }

    // ---------------- meshes ----------------

    public static Mesh Primitive(PrimitiveType type)
    {
        string key = "prim_" + type;
        Mesh m;
        if (meshCache.TryGetValue(key, out m) && m != null) return m;
        GameObject go = GameObject.CreatePrimitive(type);
        m = go.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(go);
        meshCache[key] = m;
        return m;
    }

    // Cone with its base at y=0 (radius 0.5) and tip at y=1.
    public static Mesh Cone(int sides = 10)
    {
        string key = "cone" + sides;
        Mesh m;
        if (meshCache.TryGetValue(key, out m) && m != null) return m;
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
            int b = v.Count;
            v.Add(p0); v.Add(Vector3.up); v.Add(p1);
            tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
            b = v.Count;
            v.Add(p0); v.Add(p1); v.Add(Vector3.zero);
            tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
        }
        m = Build(v, tri);
        meshCache[key] = m;
        return m;
    }

    // One crystal: a long six-sided double pyramid, base at y=0, height 1.
    public static Mesh Crystal()
    {
        Mesh m;
        if (meshCache.TryGetValue("crystal", out m) && m != null) return m;
        var v = new List<Vector3>(); var tri = new List<int>();
        const int S = 6;
        Vector3 bottom = Vector3.zero, top = Vector3.up;
        for (int i = 0; i < S; i++)
        {
            float a0 = i * Mathf.PI * 2f / S, a1 = (i + 1) * Mathf.PI * 2f / S;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.18f, 0.22f, Mathf.Sin(a0) * 0.18f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.18f, 0.22f, Mathf.Sin(a1) * 0.18f);
            Vector3 q0 = new Vector3(p0.x, 0.75f, p0.z), q1 = new Vector3(p1.x, 0.75f, p1.z);
            int b = v.Count;
            v.Add(bottom); v.Add(p1); v.Add(p0); tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
            b = v.Count;
            v.Add(p0); v.Add(p1); v.Add(q1); v.Add(q0);
            tri.Add(b); tri.Add(b + 2); tri.Add(b + 1); tri.Add(b); tri.Add(b + 3); tri.Add(b + 2);
            b = v.Count;
            v.Add(q0); v.Add(q1); v.Add(top); tri.Add(b); tri.Add(b + 2); tri.Add(b + 1);
        }
        m = Build(v, tri);
        meshCache["crystal"] = m;
        return m;
    }

    // Low-poly lumpy blob (icosahedron), radius ~0.5. Used for bushes, heather and rocks.
    public static Mesh Blob(int seed)
    {
        string key = "blob" + seed;
        Mesh m;
        if (meshCache.TryGetValue(key, out m) && m != null) return m;
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] p =
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        int[] f =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        System.Random rng = new System.Random(seed);
        for (int i = 0; i < p.Length; i++)
            p[i] = p[i].normalized * (0.42f + (float)rng.NextDouble() * 0.16f);
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i < f.Length; i += 3)
        {
            int b = v.Count;
            v.Add(p[f[i]]); v.Add(p[f[i + 1]]); v.Add(p[f[i + 2]]);
            tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
        }
        m = Build(v, tri);
        meshCache[key] = m;
        return m;
    }

    static Mesh Build(List<Vector3> v, List<int> tri)
    {
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // Combines many copies of meshes into as few renderers as possible (fast to draw).
    public static void Combine(string name, Transform parent, List<CombineInstance> parts, Material mat, bool shadows = true)
    {
        const int MaxVerts = 60000;
        var batch = new List<CombineInstance>();
        int verts = 0, index = 0;
        for (int i = 0; i <= parts.Count; i++)
        {
            bool flush = i == parts.Count || verts + parts[i].mesh.vertexCount > MaxVerts;
            if (flush && batch.Count > 0)
            {
                GameObject go = new GameObject(name + "_" + index++);
                go.transform.SetParent(parent, false);
                Mesh mesh = new Mesh();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(batch.ToArray(), true, true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                batch.Clear(); verts = 0;
            }
            if (i == parts.Count) break;
            batch.Add(parts[i]);
            verts += parts[i].mesh.vertexCount;
        }
    }

    public static CombineInstance Part(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale)
    {
        return new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, rot, scale) };
    }

    // A visible object with a mesh and material (not combined).
    public static GameObject Solid(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }
}
