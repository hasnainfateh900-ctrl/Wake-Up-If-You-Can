using UnityEngine;

// NEW. A glowing purple shard of fear thrown by the Keeper in Dream 2.
// Flies in a straight line (you can dodge it by moving sideways or sprinting).
// On hit: raises FEAR, a small amount of damage, a purple flash and a thump.
// Breaks on trees and the ground. Built entirely in code (no prefab needed).
public class FearShard : MonoBehaviour
{
    public float speed = 14f;
    public float fearOnHit = 20f;
    public float damageOnHit = 5f;
    public float lifetime = 4f;
    public float hitRadius = 0.75f;

    private Vector3 direction;
    private Transform target;
    private float age;

    public static FearShard Spawn(Vector3 from, Transform target, float speed, float fear, float damage)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "FearShard";
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        go.transform.position = from;
        go.transform.localScale = new Vector3(0.14f, 0.14f, 0.7f);

        Color glow = new Color(0.62f, 0.32f, 1f, 1f);
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Unlit/Color");
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && unlit != null)
        {
            Material m = new Material(unlit);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", glow);
            if (m.HasProperty("_Color")) m.SetColor("_Color", glow);
            r.material = m;
        }

        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = glow;
        l.range = 4f;
        l.intensity = 3f;

        TrailRenderer trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.3f;
        trail.startWidth = 0.18f;
        trail.endWidth = 0f;
        Shader trailShader = Shader.Find("Sprites/Default");
        if (trailShader != null) trail.material = new Material(trailShader);
        trail.startColor = glow;
        trail.endColor = new Color(glow.r, glow.g, glow.b, 0f);

        FearShard s = go.AddComponent<FearShard>();
        s.target = target;
        s.speed = speed;
        s.fearOnHit = fear;
        s.damageOnHit = damage;
        Vector3 aim = target.position + Vector3.up * 1.2f;
        s.direction = (aim - from).normalized;
        go.transform.rotation = Quaternion.LookRotation(s.direction);
        return s;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age > lifetime) { Destroy(gameObject); return; }

        Vector3 step = direction * speed * Time.deltaTime;
        Vector3 next = transform.position + step;

        if (target != null)
        {
            Vector3 chest = target.position + Vector3.up * 1.1f;
            if (DistanceToSegment(chest, transform.position, next) <= hitRadius)
            {
                Hit();
                return;
            }
        }

        RaycastHit hit;
        if (Physics.Raycast(transform.position, direction, out hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            bool isPlayer = target != null && (hit.transform == target || hit.transform.IsChildOf(target));
            if (!isPlayer && hit.transform.GetComponentInParent<KeeperChase>() == null)
            {
                Destroy(gameObject);
                return;
            }
        }

        transform.position = next;
        transform.Rotate(0f, 0f, 540f * Time.deltaTime, Space.Self);
    }

    void Hit()
    {
        if (FearMeter.Instance != null) FearMeter.Instance.AddFear(fearOnHit);
        if (damageOnHit > 0f && target != null)
        {
            PlayerHealth hp = target.GetComponentInParent<PlayerHealth>();
            if (hp != null) hp.TakeDamage(damageOnHit);
        }
        ProceduralSfx.Play("hit", transform.position, 1f);
        Destroy(gameObject);
    }

    static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return Vector3.Distance(p, a + ab * t);
    }
}
