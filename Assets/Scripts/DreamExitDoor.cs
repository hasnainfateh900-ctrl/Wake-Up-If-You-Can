using UnityEngine;

// Exit door that appears after all memories are released.
// FIXES:
//  - Reset() crashed (NullReferenceException) when the script was added to an object
//    without a Collider. It now adds a BoxCollider if none exists.
//  - The door used to set "entered = true" even when the mission was NOT complete yet.
//    If the trigger was touched early, the door locked itself and the player could never
//    leave the dream. It now only locks once the exit is actually accepted.
//  - If Dream Manager was left empty in the Inspector the door silently did nothing.
//    It now finds the DreamOneManager in the scene automatically.
[RequireComponent(typeof(Collider))]
public class DreamExitDoor : MonoBehaviour
{
    public DreamOneManager dreamManager;
    public string playerTag = "Player";

    private bool entered = false;

    private void Reset()
    {
        Collider doorCollider = GetComponent<Collider>();
        if (doorCollider == null)
            doorCollider = gameObject.AddComponent<BoxCollider>();
        doorCollider.isTrigger = true;
    }

    private void Awake()
    {
        if (dreamManager == null)
        {
#if UNITY_2023_1_OR_NEWER
            dreamManager = FindFirstObjectByType<DreamOneManager>();
#else
            dreamManager = FindObjectOfType<DreamOneManager>();
#endif
        }

        if (dreamManager == null)
            Debug.LogError("DreamExitDoor: no DreamOneManager found in the scene.");

        Collider c = GetComponent<Collider>();
        if (c != null && !c.isTrigger)
        {
            Debug.LogWarning("DreamExitDoor: collider was not a trigger. Setting Is Trigger = true.");
            c.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other) { TryEnter(other); }
    private void OnTriggerStay(Collider other) { TryEnter(other); }

    private void TryEnter(Collider other)
    {
        if (entered || dreamManager == null)
            return;

        bool isPlayer =
            other.CompareTag(playerTag) ||
            other.transform.root.CompareTag(playerTag);

        if (!isPlayer)
            return;

        if (!dreamManager.IsMissionComplete)
            return; // not ready yet - do NOT lock the door

        entered = true;
        Debug.Log("PLAYER ENTERED EXIT DOOR");
        dreamManager.EnterExit();
    }
}
