using UnityEngine;

// A memory the player releases by walking into it.
// FIXES:
//  - If Dream Manager was left empty the memory was "collected" but never counted, so the
//    exit door could never open. It now finds the DreamOneManager automatically.
//  - The collider is forced to be a trigger (a solid collider never fires OnTriggerEnter).
//  - If the memory also has a DreamFigure component, it now drifts up and fades out
//    instead of vanishing instantly. Without DreamFigure it behaves exactly as before.
//  - NEW: each memory can show a short line of the story when released (Memory Line),
//    with a soft chime. This is how the player learns what pushed him into the coma.
[RequireComponent(typeof(Collider))]
public class MemoryCollectible : MonoBehaviour
{
    [Header("Mission Manager")]
    public DreamOneManager dreamManager;

    [Header("Story")]
    [TextArea(2, 3)] public string memoryLine = "";

    private bool collected = false;

    private void Awake()
    {
        if (dreamManager == null)
            dreamManager = FindFirstObjectByType<DreamOneManager>();

        Collider c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        bool isPlayer =
            other.CompareTag("Player") ||
            other.transform.root.CompareTag("Player");

        if (!isPlayer || collected)
            return;

        collected = true;
        Debug.Log("MEMORY COLLECTED: " + gameObject.name);

        if (dreamManager == null)
        {
            Debug.LogError("DreamOneManager missing on " + gameObject.name);
            return;
        }

        dreamManager.FigureReleased();
        ProceduralSfx.Play("chime", transform.position, 0.8f);
        if (!string.IsNullOrEmpty(memoryLine))
            MemoryWhisper.Show(memoryLine);

        DreamFigure figure = GetComponent<DreamFigure>();
        if (figure != null)
            figure.ReleaseFigure();      // fades, then turns itself off
        else
            gameObject.SetActive(false);
    }
}
