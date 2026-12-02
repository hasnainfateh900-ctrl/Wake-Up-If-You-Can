using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// STANDALONE (v10). A lookout tower (Dreams II and III). Walk up the ramp to the platform:
// the fog thins and markers show where every crystal (purple) and every Keeper (red) is,
// with distances. In Dream III the fake crystals are marked too - you still have to guess.
// The Keepers cannot climb towers, but one waiting below still frightens you.
public class LookoutTower : MonoBehaviour
{
    public static int playersOnTop;

    float normalFog = -1f;
    bool inside;

    // Builds a tower at a ground position. Returns its root (excluded from the walking map).
    public static GameObject Build(Transform parent, Vector3 basePos, float facing, Material wood, Material dark)
    {
        const float H = 10f;
        GameObject root = new GameObject("LookoutTower");
        root.transform.SetParent(parent, false);
        root.transform.position = basePos;
        root.transform.rotation = Quaternion.Euler(0, facing, 0);
        Transform t = root.transform;

        // legs, platform and rails
        foreach (Vector2 c in new[] { new Vector2(-1.8f, -1.8f), new Vector2(1.8f, -1.8f), new Vector2(-1.8f, 1.8f), new Vector2(1.8f, 1.8f) })
            Solid("Leg", t, PrimitiveType.Cube, wood, new Vector3(c.x, H * 0.5f, c.y), Quaternion.identity, new Vector3(0.35f, H, 0.35f), true);
        Solid("Platform", t, PrimitiveType.Cube, wood, new Vector3(0, H, 0), Quaternion.identity, new Vector3(4.4f, 0.3f, 4.4f), true);
        Solid("RailN", t, PrimitiveType.Cube, dark, new Vector3(0, H + 0.6f, 2.15f), Quaternion.identity, new Vector3(4.4f, 0.12f, 0.12f), true);
        Solid("RailE", t, PrimitiveType.Cube, dark, new Vector3(2.15f, H + 0.6f, 0), Quaternion.identity, new Vector3(0.12f, 0.12f, 4.4f), true);
        Solid("RailW", t, PrimitiveType.Cube, dark, new Vector3(-2.15f, H + 0.6f, 0.6f), Quaternion.identity, new Vector3(0.12f, 0.12f, 3.2f), true);
        Solid("Roof", t, PrimitiveType.Cube, dark, new Vector3(0, H + 3f, 0), Quaternion.Euler(0, 45, 0), new Vector3(3.6f, 0.15f, 3.6f), false);
        foreach (Vector2 c in new[] { new Vector2(-1.8f, -1.8f), new Vector2(1.8f, -1.8f), new Vector2(-1.8f, 1.8f), new Vector2(1.8f, 1.8f) })
            Solid("Post", t, PrimitiveType.Cube, wood, new Vector3(c.x, H + 1.5f, c.y), Quaternion.identity, new Vector3(0.15f, 3f, 0.15f), false);

        // ramp up the south side (gentle slope, the player can walk it)
        float len = Mathf.Sqrt(H * H + 18f * 18f);
        float ang = Mathf.Atan2(H, 18f) * Mathf.Rad2Deg;
        Solid("Ramp", t, PrimitiveType.Cube, wood, new Vector3(-1.2f, H * 0.5f, -2.2f - 9f), Quaternion.Euler(-ang, 0, 0), new Vector3(1.8f, 0.25f, len), true);
        Solid("Landing", t, PrimitiveType.Cube, wood, new Vector3(-1.2f, H, -2.2f), Quaternion.identity, new Vector3(1.8f, 0.3f, 0.6f), true);

        // lantern so you can find the tower in the fog
        GameObject lg = new GameObject("Lantern");
        lg.transform.SetParent(t, false);
        lg.transform.localPosition = new Vector3(0, H + 2.4f, 0);
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.5f); l.range = 14f; l.intensity = 2.5f;
        Solid("LanternGlass", t, PrimitiveType.Sphere, Look.Glow(new Color(1f, 0.8f, 0.5f), 2f), new Vector3(0, H + 2.4f, 0), Quaternion.identity, Vector3.one * 0.35f, false);

        // the lookout zone on top
        GameObject zone = new GameObject("LookoutZone");
        zone.transform.SetParent(t, false);
        zone.transform.localPosition = new Vector3(0, H + 1.2f, 0);
        BoxCollider bz = zone.AddComponent<BoxCollider>();
        bz.isTrigger = true; bz.size = new Vector3(4.2f, 2.4f, 4.2f);
        zone.AddComponent<LookoutTower>();
        return root;
    }

    static void Solid(string name, Transform parent, PrimitiveType type, Material mat, Vector3 pos, Quaternion rot, Vector3 scale, bool collider)
    {
        GameObject go = Look.Solid(name, parent, Look.Primitive(type), mat, pos, rot, scale);
        if (collider) go.AddComponent<BoxCollider>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (inside || !IsPlayer(other)) return;
        inside = true;
        playersOnTop++;
        if (normalFog < 0f) normalFog = RenderSettings.fogDensity;
        LookoutMarkers.Show(true);
        MemoryWhisper.Show("From up here, you can see everything.", 2.5f);
    }

    void OnTriggerExit(Collider other)
    {
        if (!inside || !IsPlayer(other)) return;
        inside = false;
        playersOnTop = Mathf.Max(0, playersOnTop - 1);
        if (playersOnTop == 0) LookoutMarkers.Show(false);
    }

    void Update()
    {
        if (normalFog < 0f) return;
        float target = playersOnTop > 0 ? normalFog * 0.4f : normalFog;
        RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, target, Time.deltaTime * normalFog);
    }

    static bool IsPlayer(Collider c) { return c.CompareTag("Player") || c.transform.root.CompareTag("Player"); }
}
