using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// STANDALONE (v10). Dream III in two phases.
//  Phase 1 - THE HUNT: find the 3 real memories among the fakes while 4 Keepers hunt you
//            (one of them is hidden). Released memories are counted by DreamOneManager.
//  Phase 2 - THE TRUTH: the 3 visible Keepers fade away, the hidden one reveals itself as
//            the real Keeper, and FinalDreamDirector starts the boss fight, the conversation
//            and the endings.
public class DenialHunt : MonoBehaviour
{
    public DreamOneManager manager;
    public KeeperChase hiddenKeeper;
    public List<KeeperChase> shadowKeepers = new List<KeeperChase>();
    public Transform player;
    public ThirdPersonDreamController playerMovement;
    public TMPro.TextMeshProUGUI objectiveText;
    public string wakeScene = "WakeUp";   // the real-world scene after waking up

    bool started;

    void Update()
    {
        if (started || manager == null || !manager.IsMissionComplete) return;
        started = true;
        StartCoroutine(Truth());
    }

    IEnumerator Truth()
    {
        MemoryWhisper.Show("The others were only shadows. One of them is still hiding.");
        ProceduralSfx.Play2D("chase_sting", 0.9f);
        ChaseFX.Kick(0.5f);

        foreach (KeeperChase k in shadowKeepers)
            if (k != null) StartCoroutine(FadeAway(k));

        if (hiddenKeeper != null)
        {
            HiddenKeeper h = hiddenKeeper.GetComponent<HiddenKeeper>();
            if (h != null) h.Reveal();
        }

        yield return new WaitForSeconds(2.2f);   // shadows gone (Destroy has finished)

        if (objectiveText != null) objectiveText.text = "It was hiding all along. Face it.";
        yield return new WaitForSeconds(1.5f);

        FinalDreamDirector director = gameObject.AddComponent<FinalDreamDirector>();
        director.player = player;
        director.playerMovement = playerMovement;
        director.keeper = hiddenKeeper != null ? hiddenKeeper.transform : null;
        director.objectiveText = objectiveText;
        director.bossFightFirst = true;
        director.wakeScene = wakeScene;
        WakeUpArt art = WakeUpArt.Get();
        if (art != null && art.keeperTalkVideo != null) director.talkVideo = art.keeperTalkVideo;
    }

    IEnumerator FadeAway(KeeperChase k)
    {
        k.enabled = false;
        KeeperAttack a = k.GetComponent<KeeperAttack>();
        if (a != null) a.enabled = false;
        UnityEngine.AI.NavMeshAgent agent = k.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;

        Vector3 start = k.transform.localScale;
        float t = 0f;
        while (t < 1.6f && k != null)
        {
            t += Time.deltaTime;
            k.transform.localScale = new Vector3(start.x * (1f - t / 1.6f), start.y * (1f + t * 0.4f), start.z * (1f - t / 1.6f));
            yield return null;
        }
        if (k != null) Destroy(k.gameObject);
    }
}
