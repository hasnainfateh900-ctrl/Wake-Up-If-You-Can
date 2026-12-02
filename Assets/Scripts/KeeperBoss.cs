using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

// NEW. Dream 3 boss fight (easy difficulty).
// The Keeper chases you and attacks with a FEAR SLAM: a red circle appears under you and
// fills up; step out of it before it fills. Every slam you dodge hurts the Keeper (you
// endured the fear instead of breaking). Get hit and you lose health and gain fear.
// At longer range it also throws the occasional fear shard. At 0 health it stops and the
// conversation (cutscene) begins (FinalDreamDirector listens for OnDefeated).
public class KeeperBoss : MonoBehaviour
{
    [Header("Keeper health")]
    public float maxHealth = 100f;
    public float damagePerDodge = 20f;          // 5 dodges on easy

    [Header("Fear slam (easy)")]
    public float slamRange = 7f;
    public float slamRadius = 2.6f;
    public float windupSeconds = 1.5f;
    public float cooldownSeconds = 2.2f;
    public float playerDamage = 12f;
    public float playerFear = 12f;

    [Header("Fear shards")]
    public float shardInterval = 5f;
    public float shardMinRange = 9f;

    public float Health { get; private set; }
    public bool Defeated { get; private set; }
    public event Action OnDefeated;

    private Transform player;
    private KeeperChase chase;
    private NavMeshAgent agent;
    private bool busy;
    private float nextSlam, nextShard;
    private RectTransform hpFill;
    private GameObject hpRoot;

    void Start()
    {
        Health = maxHealth;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        chase = GetComponent<KeeperChase>();
        agent = GetComponent<NavMeshAgent>();
        nextSlam = Time.time + 2f;
        nextShard = Time.time + shardInterval;
        BuildHealthBar();
    }

    bool Active
    {
        get { return !Defeated && player != null && chase != null && chase.enabled && Time.timeScale > 0f; }
    }

    void Update()
    {
        if (hpRoot != null) hpRoot.SetActive(!Defeated && chase != null && chase.enabled);
        if (!Active || busy) return;

        PlayerHealth hp = player.GetComponentInParent<PlayerHealth>();
        if (hp != null && hp.IsDead) return;

        float d = Vector3.Distance(transform.position, player.position);
        if (d <= slamRange && Time.time >= nextSlam)
            StartCoroutine(FearSlam());
        else if (d >= shardMinRange && Time.time >= nextShard)
        {
            Vector3 from = transform.position + Vector3.up * 2.2f + transform.forward * 0.8f;
            FearShard.Spawn(from, player, 12f, 10f, 4f);
            ProceduralSfx.Play("whoosh", from, 0.9f);
            nextShard = Time.time + shardInterval;
        }
    }

    IEnumerator FearSlam()
    {
        busy = true;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;

        Vector3 center = GroundPoint(player.position);
        GameObject outer = Disc("SlamArea", center, slamRadius, new Color(0.35f, 0.02f, 0.05f, 1f), 0.02f);
        GameObject inner = Disc("SlamFill", center + Vector3.up * 0.01f, 0.01f, new Color(1f, 0.15f, 0.2f, 1f), 0.03f);

        float t = 0f;
        while (t < windupSeconds)
        {
            t += Time.deltaTime;
            float r = Mathf.Lerp(0.01f, slamRadius, t / windupSeconds);
            inner.transform.localScale = new Vector3(r * 2f, 0.03f, r * 2f);
            yield return null;
        }

        Vector3 flatPlayer = player.position; flatPlayer.y = center.y;
        bool dodged = Vector3.Distance(flatPlayer, center) > slamRadius;
        ProceduralSfx.Play(ProceduralSfx.Get("slam") != null ? "slam" : "hit", center, 1f);
        Destroy(outer);
        Destroy(inner);

        if (dodged)
        {
            TakeDamage(damagePerDodge);
        }
        else
        {
            PlayerHealth hp = player.GetComponentInParent<PlayerHealth>();
            if (hp != null) hp.TakeDamage(playerDamage);
            if (FearMeter.Instance != null) FearMeter.Instance.AddFear(playerFear);
            DamageScreenEffect fx = FindFirstObjectByType<DamageScreenEffect>();
            if (fx != null) fx.FlashRed();
        }

        if (!Defeated && agent != null && agent.isOnNavMesh) agent.isStopped = false;
        nextSlam = Time.time + cooldownSeconds;
        busy = false;
    }

    public void TakeDamage(float amount)
    {
        if (Defeated) return;
        Health = Mathf.Max(0f, Health - amount);
        if (hpFill != null) hpFill.anchorMax = new Vector2(Health / maxHealth, 1f);
        if (Health <= 0f)
        {
            Defeated = true;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            if (chase != null) chase.enabled = false;
            ProceduralSfx.Play2D("sting", 0.8f);
            if (hpRoot != null) hpRoot.SetActive(false);
            if (OnDefeated != null) OnDefeated();
        }
    }

    static Vector3 GroundPoint(Vector3 around)
    {
        // Skip the player and the Keeper themselves, so the circle lands on the ground.
        RaycastHit[] hits = Physics.RaycastAll(around + Vector3.up * 3f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Vector3 point = around;
        foreach (RaycastHit h in hits)
        {
            if (h.collider is CharacterController || h.transform.CompareTag("Player")) continue;
            if (h.transform.GetComponentInParent<KeeperChase>() != null) continue;
            if (h.distance < best) { best = h.distance; point = h.point; }
        }
        return point + Vector3.up * 0.03f;
    }

    static GameObject Disc(string name, Vector3 pos, float radius, Color color, float height)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(radius * 2f, height, radius * 2f);
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Unlit/Color");
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && unlit != null)
        {
            Material m = new Material(unlit);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            r.material = m;
        }
        return go;
    }

    void BuildHealthBar()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("KeeperHealthUI", 6);
        RectTransform root = RuntimeUI.Rect("KeeperBar", canvas.transform);
        RuntimeUI.Place(root, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(760, 26));
        hpRoot = root.gameObject;
        Image bg = RuntimeUI.Box("Back", root, new Color(0f, 0f, 0f, 0.6f));
        RuntimeUI.Fill(bg.rectTransform);
        Image fill = RuntimeUI.Box("Fill", root, new Color(0.85f, 0.12f, 0.18f, 1f));
        hpFill = fill.rectTransform;
        RuntimeUI.Stretch(hpFill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TextMeshProUGUI label = RuntimeUI.Text("Name", root, "THE KEEPER", 30, Color.white, TextAlignmentOptions.Center);
        RuntimeUI.Stretch(label.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0, 4), new Vector2(0, 44));
    }
}
