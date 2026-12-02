using UnityEngine;

// NEW. One object per dream that switches the new mechanics on, so each dream can feel
// different without rebuilding the scene:
//   Dream 1: fear rises when the Keeper is close.
//   Dream 2: fear + the Keeper throws fear shards (and is faster, set in the scene).
// It adds FearMeter to the Player and KeeperShardThrower to the Keeper at runtime.
public class DreamRules : MonoBehaviour
{
    [Header("Fear")]
    public bool useFear = true;
    public float proximityRange = 8f;
    public float proximityFearPerSecond = 6f;
    public float calmPerSecond = 4f;

    [Header("Fear shards")]
    public bool keeperThrowsShards = false;
    public float throwInterval = 2.6f;
    public float shardSpeed = 14f;
    public float fearPerHit = 20f;
    public float damagePerHit = 5f;

    void Awake()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (useFear && player != null && player.GetComponent<FearMeter>() == null)
        {
            FearMeter f = player.AddComponent<FearMeter>();
            f.proximityRange = proximityRange;
            f.proximityFearPerSecond = proximityFearPerSecond;
            f.calmPerSecond = calmPerSecond;
        }

        if (keeperThrowsShards)
        {
            foreach (KeeperChase k in FindObjectsByType<KeeperChase>(FindObjectsSortMode.None))
            {
                if (k.GetComponent<KeeperShardThrower>() != null) continue;
                KeeperShardThrower t = k.gameObject.AddComponent<KeeperShardThrower>();
                t.throwInterval = throwInterval;
                t.shardSpeed = shardSpeed;
                t.fearPerHit = fearPerHit;
                t.damagePerHit = damagePerHit;
            }
        }
    }
}
