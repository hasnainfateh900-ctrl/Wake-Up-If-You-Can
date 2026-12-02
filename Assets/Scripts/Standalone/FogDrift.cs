using UnityEngine;

// STANDALONE (v10). Soft banks of mist that drift slowly past you - keeps the dream moving.
public class FogDrift : MonoBehaviour
{
    public Color color = new Color(0.8f, 0.82f, 0.8f, 0.18f);
    public int sheets = 16;
    public float radius = 28f, speed = 1.2f;

    Transform[] items;
    Vector3[] offsets;
    float[] drift;

    void Start()
    {
        Material m = Look.Sprite(Look.SoftDot(64));
        m.color = color;
        items = new Transform[sheets]; offsets = new Vector3[sheets]; drift = new float[sheets];
        for (int i = 0; i < sheets; i++)
        {
            GameObject q = Look.Solid("Mist", transform, Look.Primitive(PrimitiveType.Quad), m, Vector3.zero, Quaternion.identity, new Vector3(Random.Range(14f, 26f), Random.Range(4f, 7f), 1f));
            q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            items[i] = q.transform;
            offsets[i] = new Vector3(Random.Range(-radius, radius), Random.Range(0.5f, 3f), Random.Range(-radius, radius));
            drift[i] = Random.Range(0.6f, 1.4f) * speed;
        }
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null || items == null) return;
        Vector3 c = cam.transform.position;
        for (int i = 0; i < items.Length; i++)
        {
            offsets[i].x += drift[i] * Time.deltaTime;
            if (offsets[i].x > radius) offsets[i].x = -radius;
            Vector3 p = new Vector3(c.x + offsets[i].x, 0, c.z + offsets[i].z);
            p.y = ForestBuilder.Height(p.x, p.z) + offsets[i].y;
            items[i].position = p;
            Vector3 look = p - c; look.y = 0;
            if (look.sqrMagnitude > 0.01f) items[i].rotation = Quaternion.LookRotation(look);
        }
    }
}
