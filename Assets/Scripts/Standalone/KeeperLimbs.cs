using UnityEngine;
using UnityEngine.AI;

// STANDALONE.
// Swings the Keeper's long arms and legs while it moves, and makes it lean in when close.
public class KeeperLimbs : MonoBehaviour
{
    public Transform leftArm, rightArm, leftLeg, rightLeg, head, body;
    NavMeshAgent agent;
    float cycle;

    void Start() { agent = GetComponentInParent<NavMeshAgent>(); }

    void Update()
    {
        float speed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
        float amount = Mathf.Clamp01(speed / 6f);
        cycle += Time.deltaTime * (2f + speed * 1.4f);
        float swing = Mathf.Sin(cycle) * 40f * amount;
        float idle = Mathf.Sin(Time.time * 1.3f) * 4f;
        if (leftArm) leftArm.localRotation = Quaternion.Euler(swing + idle - 10f, 0, 8f);
        if (rightArm) rightArm.localRotation = Quaternion.Euler(-swing - idle - 10f, 0, -8f);
        if (leftLeg) leftLeg.localRotation = Quaternion.Euler(-swing * 0.8f, 0, 0);
        if (rightLeg) rightLeg.localRotation = Quaternion.Euler(swing * 0.8f, 0, 0);
        if (head) head.localRotation = Quaternion.Euler(12f + Mathf.Sin(Time.time * 2.1f) * 5f, Mathf.Sin(Time.time * 0.7f) * 10f, 0);
        if (body) body.localRotation = Quaternion.Euler(14f + amount * 10f, 0, 0);
    }
}
