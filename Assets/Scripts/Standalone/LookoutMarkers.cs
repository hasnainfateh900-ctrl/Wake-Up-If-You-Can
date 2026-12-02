using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// STANDALONE (v10). On-screen markers shown while you stand on a lookout tower:
// purple diamonds over crystals (real AND fake), red markers over Keepers, with distance.
// The hidden Keeper in Dream III is NOT marked until it reveals itself.
public class LookoutMarkers : MonoBehaviour
{
    static LookoutMarkers instance;
    bool visible;
    Canvas canvas;
    readonly List<RectTransform> pool = new List<RectTransform>();
    readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
    readonly List<Image> icons = new List<Image>();

    public static void Show(bool on)
    {
        if (instance == null)
        {
            GameObject go = new GameObject("LookoutMarkers");
            instance = go.AddComponent<LookoutMarkers>();
            instance.canvas = RuntimeUI.CreateCanvas("LookoutMarkersUI", 15);
            instance.canvas.transform.SetParent(go.transform, false);
        }
        instance.visible = on;
        instance.canvas.enabled = on;
        if (on) ProceduralSfx.Play2D("chime", 0.4f);
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void LateUpdate()
    {
        if (!visible) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        int used = 0;
        foreach (MemoryCollectible m in FindObjectsByType<MemoryCollectible>(FindObjectsSortMode.None))
            if (m.gameObject.activeInHierarchy) Mark(cam, m.transform.position + Vector3.up * 1.5f, new Color(0.8f, 0.35f, 1f), ref used, false);
        foreach (FakeCrystal f in FindObjectsByType<FakeCrystal>(FindObjectsSortMode.None))
            Mark(cam, f.transform.position + Vector3.up * 1.5f, new Color(0.8f, 0.35f, 1f), ref used, false);
        foreach (KeeperChase k in FindObjectsByType<KeeperChase>(FindObjectsSortMode.None))
        {
            HiddenKeeper h = k.GetComponent<HiddenKeeper>();
            if (h != null && h.enabled) continue;   // the hidden one stays hidden
            Mark(cam, k.transform.position + Vector3.up * 3.2f, new Color(1f, 0.2f, 0.2f), ref used, true);
        }
        for (int i = used; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
    }

    void Mark(Camera cam, Vector3 world, Color color, ref int used, bool keeper)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z <= 0f) return;   // behind you
        if (used >= pool.Count) Grow();
        RectTransform r = pool[used];
        r.gameObject.SetActive(true);
        float scale = canvas.GetComponent<RectTransform>().localScale.x;
        r.anchoredPosition = new Vector2(sp.x, sp.y) / Mathf.Max(0.0001f, scale);
        icons[used].color = color;
        icons[used].rectTransform.localRotation = Quaternion.Euler(0, 0, keeper ? 0f : 45f);
        float d = Vector3.Distance(cam.transform.position, world);
        labels[used].text = (keeper ? "KEEPER  " : "") + Mathf.RoundToInt(d) + " m";
        labels[used].color = color;
        used++;
    }

    void Grow()
    {
        RectTransform r = RuntimeUI.Rect("Marker", canvas.transform);
        r.anchorMin = r.anchorMax = Vector2.zero;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(160, 70);
        Image icon = RuntimeUI.Box("Icon", r, Color.white);
        RuntimeUI.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(26, 26));
        TextMeshProUGUI t = RuntimeUI.Text("Dist", r, "", 22, Color.white, TextAlignmentOptions.Center);
        RuntimeUI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -18), new Vector2(200, 30));
        pool.Add(r); icons.Add(icon); labels.Add(t);
    }
}
