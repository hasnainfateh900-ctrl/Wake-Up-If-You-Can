using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// NEW (v11). The light of memory: a glowing torch the player carries.
// When a Keeper is close, press F (or left-click) to strike it: it is knocked back and
// stunned for a few seconds - your chance to escape. Limited strikes per dream:
//   Dream I: 1   Dream II: 2   Dream III: 3
// A strike is only used up when it actually hits a Keeper. It never kills a Keeper.
// Also sets the bigger stamina in Dream I (most) and Dream III (a bit more). Added automatically to the Player in any dream
// with a Keeper (original scenes and the standalone build).
public class PlayerStrike : MonoBehaviour
{
    public int strikes = 1;
    public float range = 3.6f;
    public float stunSeconds = 3f;
    public float knockback = 4.5f;
    public float fearRelief = 15f;

    [Header("Final weapon: the Blade of Dawn (boss fight only)")]
    public float bladeDamage = 7f;        // the Keeper has 100; each dodged slam also does 20
    public float bladeRange = 3.9f;
    public float bladeCooldown = 0.55f;

    KeeperBoss finalTarget;
    float nextBlade;
    Transform blade;
    TMPro.TextMeshProUGUI hudLabel;
    public bool HasFinalWeapon { get { return finalTarget != null; } }

    // Called by FinalDreamDirector when the boss fight begins.
    public void EquipFinalWeapon(KeeperBoss boss)
    {
        if (boss == null) return;
        finalTarget = boss;
        if (torch == null) BuildTorch();
        if (blade == null)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            Material m = new Material(lit);
            SetColor(m, new Color(1f, 0.97f, 0.85f));
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.6f) * 5f);
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Collider c = b.GetComponent<Collider>(); if (c != null) Destroy(c);
            b.name = "BladeOfDawn";
            b.transform.SetParent(torch, false);
            b.transform.localPosition = new Vector3(0, 0.95f, 0);
            b.transform.localScale = new Vector3(0.06f, 1.0f, 0.14f);
            b.GetComponent<Renderer>().material = m;
            blade = b.transform;
        }
        if (torchLight != null) { torchLight.range = 8f; torchBase = 2.6f; }
        if (hudLabel != null) hudLabel.text = "BLADE OF DAWN";
        foreach (UnityEngine.UI.Image p in pips) if (p != null) p.gameObject.SetActive(false);
        ProceduralSfx.Play2D("chime", 0.8f);
        MemoryWhisper.Show("Everything you held on to... becomes light. Fight back.", 3f);
    }

    public void UnequipFinalWeapon()
    {
        finalTarget = null;
        if (blade != null) blade.gameObject.SetActive(false);
    }

    IEnumerator BladeSwing()
    {
        swinging = true;
        nextBlade = Time.time + bladeCooldown;
        ProceduralSfx.Play("whoosh", transform.position, 0.9f);
        Quaternion rest = Quaternion.Euler(-20f, 0f, 0f);
        Quaternion a = Quaternion.Euler(60f, -70f, 0f), b = Quaternion.Euler(70f, 60f, 0f);
        if (torch != null)
            for (float t = 0; t < 0.14f; t += Time.deltaTime) { torch.localRotation = Quaternion.Slerp(a, b, t / 0.14f); yield return null; }

        if (finalTarget != null && !finalTarget.Defeated &&
            Vector3.Distance(finalTarget.transform.position, transform.position) <= bladeRange)
        {
            finalTarget.TakeDamage(bladeDamage);
            ProceduralSfx.Play("hit", finalTarget.transform.position, 1f);
            ChaseFX.Kick(0.3f);
            StartCoroutine(Flash(finalTarget.transform.position + Vector3.up * 1.6f));
            NavMeshAgent agent = finalTarget.GetComponent<NavMeshAgent>();
            Vector3 away = finalTarget.transform.position - transform.position; away.y = 0f;
            if (agent != null && agent.isOnNavMesh && away.sqrMagnitude > 0.01f) agent.Move(away.normalized * 1.2f);
        }
        if (torch != null)
            for (float t = 0; t < 0.18f; t += Time.deltaTime) { torch.localRotation = Quaternion.Slerp(b, rest, t / 0.18f); yield return null; }
        swinging = false;
    }

    static bool hooked;
    ThirdPersonDreamController move;
    Transform torch;
    Light torchLight;
    float torchBase;
    bool swinging;

    // HUD
    GameObject hudRoot;
    readonly List<UnityEngine.UI.Image> pips = new List<UnityEngine.UI.Image>();
    TMPro.TextMeshProUGUI hint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!hooked) { SceneManager.sceneLoaded += (s, m) => Attach(); hooked = true; }
        Attach();
    }

    static void Attach()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null || p.GetComponent<PlayerStrike>() != null) return;
        if (FindFirstObjectByType<KeeperChase>() == null) return;

        int dream = DreamNumber(SceneManager.GetActiveScene().name);
        PlayerStrike s = p.AddComponent<PlayerStrike>();
        s.strikes = Mathf.Clamp(dream, 1, 3);   // 1, 2, 3

        // Dream I only: more stamina (about 7 s of sprint, refills faster)
        ThirdPersonDreamController c = p.GetComponent<ThirdPersonDreamController>();
        if (c != null && dream == 1)          // Dream I: about 7 s of sprint
        {
            c.maxStamina = 160f;
            c.staminaRegenPerSecond = 22f;
        }
        else if (c != null && dream == 3)     // Dream III: a bit more than normal, about 6 s
        {
            c.maxStamina = 135f;
            c.staminaRegenPerSecond = 19f;
        }
    }

    static int DreamNumber(string sceneName)
    {
        string n = sceneName.Replace("_", " ").Trim();
        if (n.EndsWith("2")) return 2;
        if (n.EndsWith("3")) return 3;
        return 1;
    }

    void Start()
    {
        move = GetComponent<ThirdPersonDreamController>();
        BuildTorch();
        BuildHud();
    }

    void Update()
    {
        bool playing = Time.timeScale > 0f && (move == null || move.enabled);
        if (hudRoot != null) hudRoot.SetActive(playing);
        if (!playing) return;

        if (finalTarget != null)   // boss fight: the Blade of Dawn
        {
            bool inReach = !finalTarget.Defeated && Vector3.Distance(finalTarget.transform.position, transform.position) <= bladeRange;
            if (hint != null)
            {
                hint.text = inReach ? "F / CLICK  -  STRIKE WITH THE BLADE!" : "";
                hint.color = new Color(1f, 0.95f, 0.75f, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 6f)));
            }
            if (torchLight != null) torchLight.intensity = torchBase * (0.9f + 0.1f * Mathf.Sin(Time.time * 9f));
            if (StrikePressed() && !swinging && Time.time >= nextBlade) StartCoroutine(BladeSwing());
            return;
        }

        KeeperChase near = Nearest();
        if (hint != null)
        {
            bool show = near != null && strikes > 0;
            hint.text = show ? "F / CLICK  -  STRIKE!" : "";
            hint.color = new Color(1f, 0.9f, 0.6f, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 6f)));
        }
        if (torchLight != null) torchLight.intensity = torchBase * (strikes > 0 ? 1f : 0.25f) * (0.9f + 0.1f * Mathf.Sin(Time.time * 7f));

        if (StrikePressed() && !swinging) StartCoroutine(Swing(near));
    }

    bool StrikePressed()
    {
#if ENABLE_INPUT_SYSTEM
        bool f = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked;
        return f || click;
#else
        return Input.GetKeyDown(KeyCode.F) || (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked);
#endif
    }

    KeeperChase Nearest()
    {
        KeeperChase best = null;
        float bestD = range;
        foreach (KeeperChase k in FindObjectsByType<KeeperChase>(FindObjectsSortMode.None))
        {
            if (k == null || !k.gameObject.activeInHierarchy) continue;
            float d = Vector3.Distance(k.transform.position, transform.position);
            if (d <= bestD) { bestD = d; best = k; }
        }
        return best;
    }

    IEnumerator Swing(KeeperChase target)
    {
        swinging = true;
        ProceduralSfx.Play("whoosh", transform.position, 0.7f);

        // the torch swings forward
        if (torch != null)
        {
            Quaternion rest = torch.localRotation, hitPose = Quaternion.Euler(80f, -30f, 0f);
            for (float t = 0; t < 0.12f; t += Time.deltaTime) { torch.localRotation = Quaternion.Slerp(rest, hitPose, t / 0.12f); yield return null; }
            torch.localRotation = hitPose;
        }

        if (target != null && strikes > 0)
        {
            strikes--;
            RefreshPips();
            ProceduralSfx.Play("hit", target.transform.position, 1f);
            ProceduralSfx.Play2D("chime", 0.5f);
            ChaseFX.Kick(0.5f);
            if (FearMeter.Instance != null) FearMeter.Instance.AddFear(-fearRelief);
            StartCoroutine(Flash(target.transform.position + Vector3.up * 1.6f));
            StartCoroutine(Stun(target));
            if (strikes == 0) MemoryWhisper.Show("The light is spent. Run.", 2.5f);
        }

        if (torch != null)
        {
            Quaternion from = torch.localRotation, rest = Quaternion.Euler(-20f, 0f, 0f);
            for (float t = 0; t < 0.25f; t += Time.deltaTime) { torch.localRotation = Quaternion.Slerp(from, rest, t / 0.25f); yield return null; }
            torch.localRotation = rest;
        }
        yield return new WaitForSeconds(0.25f);
        swinging = false;
    }

    // Knock the Keeper back and freeze it, then hand it back exactly as it was.
    IEnumerator Stun(KeeperChase k)
    {
        var paused = new List<Behaviour>();
        foreach (Behaviour b in new Behaviour[] { k, k.GetComponent<KeeperAttack>(), k.GetComponent<KeeperShardThrower>() })
            if (b != null && b.enabled) { b.enabled = false; paused.Add(b); }

        NavMeshAgent agent = k.GetComponent<NavMeshAgent>();
        Vector3 away = k.transform.position - transform.position; away.y = 0f;
        away = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            for (float t = 0; t < 0.25f; t += Time.deltaTime)
            {
                if (agent == null || !agent.isOnNavMesh) break;
                agent.Move(away * knockback * (Time.deltaTime / 0.25f));
                yield return null;
            }
        }
        yield return new WaitForSeconds(stunSeconds);
        if (k == null) yield break;
        // During a cutscene (player frozen) leave the Keeper as the cutscene wants it.
        if (move != null && !move.enabled) yield break;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
        foreach (Behaviour b in paused) if (b != null) b.enabled = true;
    }

    IEnumerator Flash(Vector3 at)
    {
        GameObject go = new GameObject("StrikeFlash");
        go.transform.position = at;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.9f, 0.65f); l.range = 12f;
        for (float t = 0; t < 0.5f; t += Time.deltaTime) { l.intensity = Mathf.Lerp(8f, 0f, t / 0.5f); yield return null; }
        Destroy(go);
    }

    // ---------------- visuals ----------------

    void BuildTorch()
    {
        torch = new GameObject("LightOfMemory").transform;
        torch.SetParent(transform, false);
        torch.localPosition = new Vector3(0.38f, 1.05f, 0.25f);
        torch.localRotation = Quaternion.Euler(-20f, 0f, 0f);

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");
        Material handle = new Material(lit);
        SetColor(handle, new Color(0.25f, 0.18f, 0.12f));
        Material glow = new Material(lit);
        SetColor(glow, new Color(1f, 0.85f, 0.55f));
        glow.EnableKeyword("_EMISSION");
        if (glow.HasProperty("_EmissionColor")) glow.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.45f) * 3f);

        Part(PrimitiveType.Cylinder, handle, new Vector3(0, 0.2f, 0), new Vector3(0.05f, 0.25f, 0.05f));
        Part(PrimitiveType.Sphere, glow, new Vector3(0, 0.5f, 0), new Vector3(0.14f, 0.18f, 0.14f));

        GameObject lg = new GameObject("TorchLight");
        lg.transform.SetParent(torch, false);
        lg.transform.localPosition = new Vector3(0, 0.55f, 0);
        torchLight = lg.AddComponent<Light>();
        torchLight.type = LightType.Point; torchLight.color = new Color(1f, 0.82f, 0.55f); torchLight.range = 5f;
        torchLight.intensity = torchBase = 1.4f;
    }

    void Part(PrimitiveType type, Material m, Vector3 pos, Vector3 scale)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        go.transform.SetParent(torch, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = m;
    }

    static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    void BuildHud()
    {
        Canvas c = RuntimeUI.CreateCanvas("StrikeUI", 6);
        c.transform.SetParent(transform, false);
        RectTransform root = RuntimeUI.Rect("Strikes", c.transform);
        RuntimeUI.Place(root, new Vector2(1f, 1f), new Vector2(-100, -186), new Vector2(250, 22));
        TMPro.TextMeshProUGUI label = RuntimeUI.Text("Label", root, "LIGHT", 20, new Color(1f, 0.9f, 0.65f), TMPro.TextAlignmentOptions.Right);
        hudLabel = label;
        RuntimeUI.Stretch(label.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-120, -4), new Vector2(-10, 4));
        for (int i = 0; i < strikes; i++)
        {
            UnityEngine.UI.Image pip = RuntimeUI.Box("Pip", root, new Color(1f, 0.85f, 0.5f));
            RuntimeUI.Place(pip.rectTransform, new Vector2(0f, 0.5f), new Vector2(4 + i * 30, 0), new Vector2(20, 20));
            pip.rectTransform.pivot = new Vector2(0f, 0.5f);
            pips.Add(pip);
        }
        hint = RuntimeUI.Text("Hint", c.transform, "", 34, Color.white, TMPro.TextAlignmentOptions.Center);
        RuntimeUI.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 230), new Vector2(900, 60));
        hint.fontStyle = TMPro.FontStyles.Bold;
        hudRoot = c.gameObject;
        RefreshPips();
    }

    void RefreshPips()
    {
        for (int i = 0; i < pips.Count; i++)
            if (pips[i] != null) pips[i].color = i < strikes ? new Color(1f, 0.85f, 0.5f, 1f) : new Color(1f, 1f, 1f, 0.15f);
    }
}
