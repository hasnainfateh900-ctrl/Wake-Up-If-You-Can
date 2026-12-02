using UnityEngine;

// The Keeper hits the player when close enough.
// FIXES:
//  - Finds the Player (by tag) and the DamageScreenEffect automatically if left empty.
//  - PlayerHealth is found on the player, its parent or its children.
//  - Stops attacking once the player is dead.
//  - Plays an "Attack" trigger on the Keeper's Animator if the controller has one
//    (add a Trigger parameter named Attack + a transition to a punch state to use it).
//  - Optional line-of-sight check so the Keeper can't hit through trees.
//  - Red circle in the Scene view shows the attack range.
public class KeeperAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    public float attackDistance = 2.5f;
    public float damage = 10f;
    public float attackCooldown = 1.5f;
    public bool requireLineOfSight = false;
    public LayerMask obstacleMask = ~0;

    [Header("References")]
    public Transform player;
    public DamageScreenEffect damageEffect;
    public Animator keeperAnimator;
    public string playerTag = "Player";
    public string attackTrigger = "Attack";

    private float nextAttackTime = 0f;
    private PlayerHealth playerHealth;
    private bool hasAttackTrigger;

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag(playerTag);
            if (p != null) player = p.transform;
        }

        if (player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
            if (playerHealth == null) playerHealth = player.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null) playerHealth = player.GetComponentInChildren<PlayerHealth>();
        }

        if (damageEffect == null)
            damageEffect = FindFirstObjectByType<DamageScreenEffect>();

        if (keeperAnimator == null)
            keeperAnimator = GetComponentInChildren<Animator>();

        if (keeperAnimator != null && keeperAnimator.runtimeAnimatorController != null)
        {
            int hash = Animator.StringToHash(attackTrigger);
            foreach (AnimatorControllerParameter p in keeperAnimator.parameters)
                if (p.nameHash == hash && p.type == AnimatorControllerParameterType.Trigger)
                    hasAttackTrigger = true;
        }

        if (playerHealth == null)
            Debug.LogError("KeeperAttack: PlayerHealth not found. Tag your player 'Player' and add PlayerHealth to it.");
    }

    void Update()
    {
        if (player == null || playerHealth == null || playerHealth.IsDead)
            return;

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance <= attackDistance && Time.time >= nextAttackTime && HasLineOfSight())
        {
            playerHealth.TakeDamage(damage);

            if (damageEffect != null)
                damageEffect.FlashRed();

            if (hasAttackTrigger)
                keeperAnimator.SetTrigger(attackTrigger);

            nextAttackTime = Time.time + attackCooldown;
            Debug.Log("KEEPER ATTACKED!");
        }
    }

    private bool HasLineOfSight()
    {
        if (!requireLineOfSight) return true;

        Vector3 from = transform.position + Vector3.up * 1.2f;
        Vector3 to = player.position + Vector3.up * 1.0f;
        RaycastHit hit;
        if (Physics.Linecast(from, to, out hit, obstacleMask, QueryTriggerInteraction.Ignore))
            return hit.transform == player || hit.transform.IsChildOf(player) || hit.transform.IsChildOf(transform);
        return true;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackDistance);
    }
}
