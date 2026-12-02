using UnityEngine;

// NEW. Makes the Keeper throw fear shards at the player (Dream 2).
// Only throws while it is chasing (not during the intro or ending), when the player is
// between minRange and maxRange, and when it has a clear line to the player.
// Added to the Keeper automatically by DreamRules when "Keeper Throws Shards" is ticked.
public class KeeperShardThrower : MonoBehaviour
{
    public float minRange = 4f;
    public float maxRange = 22f;
    public float throwInterval = 2.6f;
    public float shardSpeed = 14f;
    public float fearPerHit = 20f;
    public float damagePerHit = 5f;

    private Transform player;
    private KeeperChase chase;
    private Animator animator;
    private bool hasThrowTrigger;
    private float nextThrow;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        chase = GetComponent<KeeperChase>();
        animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            int hash = Animator.StringToHash("Attack");
            foreach (AnimatorControllerParameter prm in animator.parameters)
                if (prm.nameHash == hash && prm.type == AnimatorControllerParameterType.Trigger) hasThrowTrigger = true;
        }
        nextThrow = Time.time + throwInterval;
    }

    void Update()
    {
        if (player == null || chase == null || !chase.enabled || Time.time < nextThrow)
            return;

        PlayerHealth hp = player.GetComponentInParent<PlayerHealth>();
        if (hp != null && hp.IsDead) return;

        float d = Vector3.Distance(transform.position, player.position);
        if (d < minRange || d > maxRange) return;

        Vector3 from = transform.position + Vector3.up * 2.2f + transform.forward * 0.8f;
        Vector3 to = player.position + Vector3.up * 1.2f;
        RaycastHit hit;
        if (Physics.Linecast(from, to, out hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!(hit.transform == player || hit.transform.IsChildOf(player))) { nextThrow = Time.time + 0.5f; return; }
        }

        if (hasThrowTrigger) animator.SetTrigger("Attack");
        FearShard.Spawn(from, player, shardSpeed, fearPerHit, damagePerHit);
        ProceduralSfx.Play("whoosh", from, 0.9f);
        nextThrow = Time.time + throwInterval + Random.Range(-0.6f, 0.6f);
    }
}
