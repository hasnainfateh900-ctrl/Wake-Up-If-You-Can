using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;

// NEW. Runs Dream 3 - DENIAL (the final dream).
// No memories here. First a boss fight (KeeperBoss, easy): the Keeper chases and attacks,
// you dodge its fear slams, and every dodge weakens it. At 0 health the cutscene starts:
// the Keeper talks to you, and midway the truth is revealed - the Keeper IS the player,
// the exhausted part of him that keeps him asleep so he never has to face the pressure
// and depression that put him here. Its body turns into a shadow copy of the player.
// The player then chooses to WAKE UP or STAY, and each has its own ending.
//
// Every line of dialogue and both endings can be edited in the Inspector (Dialogue list).
// Speaker "KEEPER" shows as "THE KEEPER" before the reveal and "YOU" after it.
// Actions: "reveal" (flash + name change, runs before the line), "wake" or "stay" (ending,
// runs after the line). A node with choices shows buttons; each choice jumps to a node id.
[Serializable]
public class DialogueChoice
{
    public string label;
    public string goTo;
    public DialogueChoice() { }
    public DialogueChoice(string label, string goTo) { this.label = label; this.goTo = goTo; }
}

[Serializable]
public class DialogueNode
{
    public string id;
    public string speaker;
    [TextArea(2, 4)] public string text;
    public string next;
    public string action;
    public DialogueChoice[] choices = new DialogueChoice[0];

    public DialogueNode() { }
    public DialogueNode(string id, string speaker, string text, string next = null, string action = null, params DialogueChoice[] choices)
    {
        this.id = id; this.speaker = speaker; this.text = text; this.next = next; this.action = action;
        this.choices = choices ?? new DialogueChoice[0];
    }
}

public class FinalDreamDirector : MonoBehaviour
{
    [Header("References (found automatically if empty)")]
    public Transform player;
    public Behaviour playerMovement;
    public Transform keeper;
    public TextMeshProUGUI objectiveText;

    [Header("Encounter")]
    public bool bossFightFirst = true;
    public float talkDistance = 4f;
    public float keeperWalkSpeed = 1.6f;      // only used when there is no boss fight
    public string objectiveMessage = "Dodge the red circles - and strike it with the Blade of Dawn (F / click).";
    public string keeperName = "THE KEEPER";
    public string revealedName = "YOU";

    [Header("Endings")]
    public string mainMenuScene = "MainMenu";
    public string stayLoopScene = "Scene 1";
    [Tooltip("v10: scene to load after the wake-up (e.g. the real-world hospital room). Empty = old text epilogue.")]
    public string wakeScene = "";
    [Header("Optional AI cutscene (v13)")]
    [Tooltip("A video of the Keeper and the player talking. If set, it plays after the boss fight instead of the spoken dialogue, then the final choice appears.")]
    public UnityEngine.Video.VideoClip talkVideo;
    [Tooltip("Dialogue node to continue from after the video (the one with the final choice).")]
    public string afterVideoNode = "stay";
    public string bossMusic = "boss_metal";
    [TextArea(1, 3)]
    public string[] wakeEpilogue =
    {
        "Beep... beep... beep...",
        "A hospital room. Morning light through the blinds.",
        "Someone is holding your hand. They never left.",
        "It is still heavy. But you are not carrying it alone anymore."
    };
    [TextArea(1, 3)]
    public string[] stayEpilogue =
    {
        "The fog closes in, soft and quiet.",
        "Far away, someone is still waiting for you.",
        "The dream begins again."
    };
    [TextArea(2, 4)]
    public string supportMessage = "If you or someone you know is struggling, please talk to someone you trust.\nIn the U.S., you can call or text 988 any time.";

    [Header("Dialogue (edit freely)")]
    public List<DialogueNode> dialogue = DefaultDialogue();

    private KeeperAttack[] keeperAttacks;
    private KeeperChase keeperChase;
    private DialogueUI ui;
    private bool encounterStarted;
    private bool objectiveShown;
    private string currentKeeperName;
    private KeeperBoss boss;
    private bool bossDefeated;

    void Start()
    {
        currentKeeperName = keeperName;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (playerMovement == null && player != null)
            playerMovement = player.GetComponent<ThirdPersonDreamController>();

        keeperChase = FindFirstObjectByType<KeeperChase>();
        if (keeper == null && keeperChase != null) keeper = keeperChase.transform;

        if (objectiveText == null)
        {
            DreamOneManager m = FindFirstObjectByType<DreamOneManager>();
            if (m != null) objectiveText = m.objectiveText;
        }

        // No memories in the final dream.
        foreach (MemoryCollectible mem in FindObjectsByType<MemoryCollectible>(FindObjectsSortMode.None))
            mem.gameObject.SetActive(false);

        // The Keeper never attacks here; it only walks toward you.
        keeperAttacks = FindObjectsByType<KeeperAttack>(FindObjectsSortMode.None);
        DisableAttacks();

        if (keeperChase != null)
            keeperChase.detectionRange = 999f;

        if (keeper != null && bossFightFirst)
        {
            boss = keeper.GetComponent<KeeperBoss>();
            if (boss == null) boss = keeper.gameObject.AddComponent<KeeperBoss>();
            boss.OnDefeated += () => bossDefeated = true;
        }
        else if (keeper != null)
        {
            NavMeshAgent agent = keeper.GetComponent<NavMeshAgent>();
            if (agent != null) agent.speed = keeperWalkSpeed;
        }
    }

    void Update()
    {
        if (encounterStarted) return;

        DisableAttacks();

        bool introDone = playerMovement == null || playerMovement.enabled;
        if (!introDone) return;

        if (!objectiveShown)
        {
            if (objectiveText != null) objectiveText.text = objectiveMessage;
            objectiveShown = true;
            if (bossFightFirst && boss != null)
            {
                DreamAmbience.PlayOverride(bossMusic, 0.7f);
                PlayerStrike blade = player != null ? player.GetComponent<PlayerStrike>() : null;
                if (blade != null) blade.EquipFinalWeapon(boss);
            }
        }

        bool ready = bossFightFirst
            ? bossDefeated
            : player != null && keeper != null && Vector3.Distance(player.position, keeper.position) <= talkDistance;
        if (ready)
            StartCoroutine(Encounter());
    }

    void DisableAttacks()
    {
        if (keeperAttacks == null) return;
        foreach (KeeperAttack k in keeperAttacks)
            if (k != null && k.enabled) k.enabled = false;
    }

    IEnumerator Encounter()
    {
        encounterStarted = true;
        DreamAmbience.StopOverride(3f);
        PlayerStrike strike = player != null ? player.GetComponent<PlayerStrike>() : null;
        if (strike != null) strike.UnequipFinalWeapon();

        if (playerMovement != null) playerMovement.enabled = false;
        if (keeperChase != null) keeperChase.enabled = false;
        if (objectiveText != null) objectiveText.text = "";

        if (bossFightFirst && player != null && keeper != null)
        {
            // the beaten Keeper staggers up to the player for the conversation
            Vector3 dir = keeper.position - player.position; dir.y = 0f;
            if (dir.magnitude > talkDistance)
            {
                NavMeshAgent agent = keeper.GetComponent<NavMeshAgent>();
                Vector3 spot = player.position + dir.normalized * (talkDistance - 0.5f);
                if (agent != null && agent.isOnNavMesh) agent.Warp(spot); else keeper.position = spot;
            }
        }
        FaceEachOther();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ui = DialogueUI.Create();
        yield return ui.Fade(new Color(0f, 0f, 0f, 0.35f), 1.2f);

        string ending = null;
        DialogueNode node = Find(dialogue.Count > 0 ? dialogue[0].id : null);

        if (talkVideo != null)   // AI cutscene of the conversation, then straight to the final choice
        {
            ui.SetPanelVisible(false);
            yield return VideoCutscene.Play(Camera.main, talkVideo);
            currentKeeperName = revealedName;
            BecomeShadowSelf();
            DialogueNode after = Find(afterVideoNode);
            if (after != null) node = after;
        }
        int safety = 0;

        while (node != null && ending == null && safety++ < 200)
        {
            if (node.action == "reveal")
            {
                yield return ui.Flash(Color.white);
                currentKeeperName = revealedName;
                BecomeShadowSelf();
            }

            string speaker = node.speaker == "KEEPER" ? currentKeeperName : (node.speaker ?? "");

            if (node.choices != null && node.choices.Length > 0)
            {
                string[] labels = new string[node.choices.Length];
                for (int i = 0; i < labels.Length; i++) labels[i] = node.choices[i].label;
                int picked = 0;
                yield return ui.ShowChoices(speaker, node.text, labels, i => picked = i);
                node = Find(node.choices[picked].goTo);
                continue;
            }

            yield return ui.ShowLine(speaker, node.text);

            if (node.action == "wake" || node.action == "stay")
            {
                ending = node.action;
                break;
            }
            node = Find(node.next);
        }

        if (ending == "stay")
            yield return StayEnding();
        else
            yield return WakeEnding();
    }

    IEnumerator WakeEnding()
    {
        ui.SetPanelVisible(false);
        // v10: the Keeper - now wearing your face - turns to dust before the light comes
        GameObject self = shadowSelf != null ? shadowSelf : (keeper != null ? keeper.gameObject : null);
        if (self != null) yield return DustAway(self);
        if (!string.IsNullOrEmpty(wakeScene) && Application.CanStreamedLevelBeLoaded(SceneNames.Resolve(wakeScene)))
        {
            DreamAmbience.FadeOutMusic(2f);
            ProceduralSfx.Play2D("wake", 0.9f);
            yield return ui.Fade(Color.white, 3f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.Resolve(wakeScene));
            yield break;
        }
        DreamAmbience.FadeOutMusic(2f);
        ProceduralSfx.Play2D("wake", 0.9f);
        yield return ui.Fade(Color.white, 2.5f);
        yield return ui.ShowCenterLines(wakeEpilogue, new Color(0.08f, 0.08f, 0.1f, 1f), 2.6f);
        yield return ui.Fade(Color.black, 1.5f);
        yield return ui.ShowCenterLines(new[] { "WAKE UP IF YOU CAN" }, Color.white, 3f);
        if (!string.IsNullOrEmpty(supportMessage))
            yield return ui.ShowCenterLines(new[] { supportMessage }, new Color(0.85f, 0.85f, 0.9f, 1f), 4f);
        LoadSceneSafe(mainMenuScene);
    }

    IEnumerator StayEnding()
    {
        ui.SetPanelVisible(false);
        DreamAmbience.FadeOutMusic(3f);
        ProceduralSfx.Play2D("sting", 0.7f);
        yield return ui.Fade(Color.black, 3f);
        yield return ui.ShowCenterLines(stayEpilogue, new Color(0.75f, 0.75f, 0.8f, 1f), 2.4f);
        LoadSceneSafe(stayLoopScene);
    }

    void LoadSceneSafe(string sceneName)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (Application.CanStreamedLevelBeLoaded(SceneNames.Resolve(sceneName)))
            SceneManager.LoadScene(SceneNames.Resolve(sceneName));
        else if (Application.CanStreamedLevelBeLoaded(SceneNames.Resolve(mainMenuScene)))
            SceneManager.LoadScene(SceneNames.Resolve(mainMenuScene));
        else
            Debug.LogError("FinalDreamDirector: add '" + sceneName + "' to File > Build Settings.");
    }

    // The Keeper's creature body disappears and a darker copy of the player stands there.
    void BecomeShadowSelf()
    {
        if (keeper == null) return;
        foreach (Renderer r in keeper.GetComponentsInChildren<Renderer>())
            r.enabled = false;

        GameObject shadow = new GameObject("Shadow Self");
        shadow.transform.position = keeper.position;
        shadow.transform.rotation = keeper.rotation;
        RaycastHit hit;
        if (Physics.Raycast(keeper.position + Vector3.up * 2f, Vector3.down, out hit, 10f, ~0, QueryTriggerInteraction.Ignore))
            shadow.transform.position = hit.point;
        PlayerAvatar a = shadow.AddComponent<PlayerAvatar>();
        a.shadowVersion = true;
        shadowSelf = shadow;
    }

    private GameObject shadowSelf;

    // The figure breaks apart from the top down into drifting dust.
    IEnumerator DustAway(GameObject figure)
    {
        ProceduralSfx.Play(ProceduralSfx.Get("dust") != null ? "dust" : "whoosh", figure.transform.position, 1f);
        Renderer[] parts = figure.GetComponentsInChildren<Renderer>();
        System.Array.Sort(parts, (x, y) => y.bounds.center.y.CompareTo(x.bounds.center.y));

        GameObject dustGo = new GameObject("Dust");
        dustGo.transform.position = figure.transform.position + Vector3.up * 1f;
        ParticleSystem ps = dustGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.15f, 0.13f, 0.17f), new Color(0.55f, 0.5f, 0.6f));
        main.gravityModifier = -0.08f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 3000;
        var em = ps.emission; em.rateOverTime = 0f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(0.6f, 1.8f, 0.4f);
        var vel = ps.velocityOverLifetime; vel.enabled = true;
        // all three must use the same mode (two constants), or Unity refuses to emit
        vel.x = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        vel.y = new ParticleSystem.MinMaxCurve(0.1f, 0.6f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        var pr = dustGo.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null) pr.sharedMaterial = new Material(sh);
        ps.Play();

        float duration = 2.6f;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null) continue;
            ps.transform.position = parts[i].bounds.center;
            ps.Emit(140);
            parts[i].enabled = false;
            yield return new WaitForSeconds(duration / Mathf.Max(1, parts.Length));
        }
        ps.transform.position = figure.transform.position + Vector3.up;
        ps.Emit(300);
        yield return new WaitForSeconds(1.2f);
    }

    void FaceEachOther()
    {
        if (player == null || keeper == null) return;
        Vector3 toKeeper = keeper.position - player.position; toKeeper.y = 0f;
        if (toKeeper.sqrMagnitude > 0.001f)
        {
            player.rotation = Quaternion.LookRotation(toKeeper);
            keeper.rotation = Quaternion.LookRotation(-toKeeper);
        }
    }

    DialogueNode Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (DialogueNode n in dialogue)
            if (n.id == id) return n;
        Debug.LogWarning("FinalDreamDirector: no dialogue node with id '" + id + "'.");
        return null;
    }

    // Draft script - edit in the Inspector once the story is final.
    static List<DialogueNode> DefaultDialogue()
    {
        return new List<DialogueNode>
        {
            new DialogueNode("start", "KEEPER", "Enough... You've proven you can survive me.", "light"),
            new DialogueNode("light", "KEEPER", "So why keep fighting? Every time you reach for the light, I am the one standing in front of it.", null, null,
                new DialogueChoice("Who are you?", "who"),
                new DialogueChoice("Why won't you let me go?", "why1")),
            new DialogueNode("who", "KEEPER", "You already know. I have been with you for a long time.", "look"),
            new DialogueNode("why1", "KEEPER", "Because I know what is waiting on the other side.", "look"),
            new DialogueNode("look", "KEEPER", "Look at me. Really look.", "truth"),
            new DialogueNode("truth", "KEEPER", "I am you. The part of you that got so tired... it decided to stop.", null, "reveal",
                new DialogueChoice("Why are you keeping me here?", "why"),
                new DialogueChoice("What is waiting out there?", "why")),
            new DialogueNode("why", "KEEPER", "The pressure. The expectations. The voice that says it is never enough. It is all still out there.", "hurt"),
            new DialogueNode("hurt", "KEEPER", "You carried it alone until it crushed you. In here, nobody needs anything from you.", "stay"),
            new DialogueNode("stay", "KEEPER", "So stay. It is quiet here. You don't have to be anyone.", null, null,
                new DialogueChoice("I'm ready to wake up.", "wake1"),
                new DialogueChoice("Let me stay a little longer.", "stay1")),
            new DialogueNode("wake1", "KEEPER", "It will still be heavy. But you don't have to carry it alone this time.", "wake2"),
            new DialogueNode("wake2", "KEEPER", "Tell someone. Let them help. I will get quieter, if you let them in.", null, "wake"),
            new DialogueNode("stay1", "KEEPER", "Rest, then. The fog will hold you.", null, "stay"),
        };
    }
}
