using UnityEngine;
using UnityEngine.AI;

// The Keeper chases the player across the NavMesh.
// FIXES:
//  - LOG SPAM: "KEEPER: Player detected" was printed EVERY FRAME (999+ messages in the
//    test video), which slows the editor. It now logs only when the Keeper starts or
//    stops chasing.
//  - NEVER ATTACKING / STANDING TOO CLOSE: Stop Distance (2.5) was the same as the attack
//    range (2.5), so the Keeper often stopped just outside it, and the player could walk
//    right into it. The stop distance is now kept safely inside KeeperAttack's range.
//  - RUNNING IN PLACE: "IsRunning" stayed true while the Keeper stood next to the player.
//    It now follows the Keeper's real speed.
//  - The Keeper now turns to face the player when it stops next to them.
//  - It stops chasing once the player is dead, and when this script is switched off
//    (during the intro and the ending) the Keeper actually stops moving.
//  - Finds the Player (by tag) and its Animator automatically if left empty.
//  - Path is recalculated 5 times a second instead of every frame (cheaper).
[RequireComponent(typeof(NavMeshAgent))]
public class KeeperChase : MonoBehaviour
{
    public Transform player;
    public Animator keeperAnimator;

    public float detectionRange = 20f;
    public float stopDistance = 2f;

    [Header("Tuning")]
    public float repathInterval = 0.2f;
    public float turnSpeed = 8f;
    public bool logStateChanges = true;

    private NavMeshAgent agent;
    private KeeperAttack keeperAttack;
    private PlayerHealth playerHealth;
    private bool chasing;
    private float nextRepathTime;
    private bool hasIsRunning;
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        keeperAttack = GetComponent<KeeperAttack>();
    }

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player == null)
        {
            Debug.LogError("KEEPER ERROR: Player is not assigned and no object is tagged 'Player'!");
            return;
        }

        playerHealth = player.GetComponentInParent<PlayerHealth>();
        if (playerHealth == null) playerHealth = player.GetComponentInChildren<PlayerHealth>();

        if (keeperAnimator == null)
            keeperAnimator = GetComponentInChildren<Animator>();

        hasIsRunning = false;
        if (keeperAnimator != null && keeperAnimator.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in keeperAnimator.parameters)
                if (p.nameHash == IsRunningHash && p.type == AnimatorControllerParameterType.Bool)
                    hasIsRunning = true;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("KEEPER ERROR: Keeper is not on the NavMesh! Move it onto the baked NavMesh.");
            return;
        }

        Debug.Log("KEEPER READY: Chase system started.");
    }

    void Update()
    {
        if (player == null || !agent.isOnNavMesh)
            return;

        if (playerHealth != null && playerHealth.IsDead)
        {
            StopChase();
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance <= detectionRange)
        {
            if (!chasing)
            {
                chasing = true;
                if (logStateChanges) Debug.Log("KEEPER: Player detected. Distance: " + distance.ToString("F1"));
            }

            agent.isStopped = false;
            agent.stoppingDistance = EffectiveStopDistance();

            if (Time.time >= nextRepathTime)
            {
                agent.SetDestination(player.position);
                nextRepathTime = Time.time + repathInterval;
            }

            if (distance <= agent.stoppingDistance + 0.3f)
                FacePlayer();
        }
        else if (chasing)
        {
            chasing = false;
            if (logStateChanges) Debug.Log("KEEPER: Lost the player.");
            StopChase();
        }

        SetRunning(chasing && agent.velocity.sqrMagnitude > 0.05f);
    }

    // True while the Keeper is actively hunting the player (used by ChaseFX).
    public bool IsChasing { get { return chasing && enabled; } }

    float EffectiveStopDistance()
    {
        float s = stopDistance;
        if (keeperAttack != null)
            s = Mathf.Min(s, keeperAttack.attackDistance - 0.5f);
        return Mathf.Max(0.5f, s);
    }

    void FacePlayer()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * turnSpeed);
    }

    void StopChase()
    {
        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = true;
        SetRunning(false);
    }

    void OnDisable()
    {
        chasing = false;
        StopChase();
    }

    void SetRunning(bool running)
    {
        if (keeperAnimator != null && hasIsRunning)
            keeperAnimator.SetBool(IsRunningHash, running);
    }
}
