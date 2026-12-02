using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// Controls Dream One: release N memory figures -> exit door appears -> fade out -> next scene.
// FIXES:
//  - Added IsMissionComplete so the exit door can check before locking itself.
//  - Added FigureReleased(DreamFigure) that ignores the same figure being counted twice.
//    (The old FigureReleased() with no argument still works for existing calls/buttons.)
//  - The Keeper is switched off when the exit sequence starts, so the player can no
//    longer be killed during the fade-out (which caused Game Over on top of the ending).
//  - Fade uses unscaled time, so it still finishes if the game is paused (timeScale = 0).
//  - Loading a scene that is not in File > Build Settings threw an error and stopped the
//    game. It now checks first and shows a clear message instead.
//  - ENDING: your scene has a MISSION PASSED panel, but nothing ever showed it, so the game
//    ended on a black screen. It is now shown at the end, then the game returns to the
//    main menu after a few seconds (set Return To Menu Delay to 0 to stay).
public class DreamOneManager : MonoBehaviour
{
    [Header("Mission")]
    public int figuresToRelease = 3;
    public GameObject exitDoor;
    public TextMeshProUGUI objectiveText;
    public CanvasGroup fadeGroup;
    public float fadeSpeed = 0.55f;
    public string nextSceneName = "";
    public string objectivePrefix = "Let go of the memories: ";
    public string completeMessage = "You have let go. Find the light.";

    [Header("Ending (used when Next Scene Name is empty)")]
    public GameObject missionPassedPanel;
    public float returnToMenuDelay = 5f;
    public string mainMenuSceneName = "MainMenu";

    [Header("Guide to the exit (v9c)")]
    public bool guideToExit = true;          // light beam + direction and distance in the objective
    public Color beaconColor = new Color(1f, 0.93f, 0.75f, 0.6f);

    private int releasedFigures;
    private bool missionComplete;
    private bool exiting;
    private readonly HashSet<DreamFigure> countedFigures = new HashSet<DreamFigure>();

    public bool IsMissionComplete { get { return missionComplete; } }

    void Start()
    {
        if (exitDoor != null)
            exitDoor.SetActive(false);

        if (fadeGroup != null)
        {
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
        }

        UpdateObjective();
    }

    // Preferred: pass the figure so it can never be counted twice.
    public void FigureReleased(DreamFigure figure)
    {
        if (figure != null && !countedFigures.Add(figure))
            return;
        FigureReleased();
    }

    public void FigureReleased()
    {
        if (missionComplete) return;

        releasedFigures = Mathf.Min(releasedFigures + 1, figuresToRelease);
        UpdateObjective();

        if (releasedFigures >= figuresToRelease)
        {
            missionComplete = true;

            if (exitDoor != null)
                exitDoor.SetActive(true);

            if (objectiveText != null)
                objectiveText.text = completeMessage;

            if (guideToExit && exitDoor != null)
            {
                MakeExitEasyToFind();
                StartCoroutine(GuideToExit());
            }
        }
    }

    void UpdateObjective()
    {
        if (objectiveText != null)
        {
            objectiveText.text = objectivePrefix + releasedFigures + " / " + figuresToRelease;
        }
    }

    // ---------------- guide to the exit ----------------

    void MakeExitEasyToFind()
    {
        Transform door = exitDoor.transform;
        ProceduralSfx.Play2D("wake", 0.55f);

        // A deeper trigger, so you can't walk past a paper-thin exit
        BoxCollider box = exitDoor.GetComponent<BoxCollider>();
        if (box != null)
        {
            float depth = box.size.z * Mathf.Abs(door.lossyScale.z);
            if (depth < 2.5f) box.size = new Vector3(box.size.x, box.size.y, 2.5f / Mathf.Max(0.01f, Mathf.Abs(door.lossyScale.z)));
            box.isTrigger = true;
        }

        // Tall beam of light, visible through the fog (unless the exit already has one)
        if (door.Find("Beam") != null) return;
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "ExitBeam";
        Collider bc = beam.GetComponent<Collider>();
        if (bc != null) Destroy(bc);
        beam.transform.position = door.position + Vector3.up * 30f;
        beam.transform.localScale = new Vector3(2.2f, 30f, 2.2f);
        Shader sh = Shader.Find("Legacy Shaders/Particles/Additive");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            Material m = new Material(sh);
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", beaconColor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", beaconColor);
            Renderer r = beam.GetComponent<Renderer>();
            r.material = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Warm glow on the ground at the exit
        if (exitDoor.GetComponentInChildren<Light>() == null)
        {
            GameObject lg = new GameObject("ExitGlow");
            lg.transform.position = door.position + Vector3.up * 2f;
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.92f, 0.75f);
            l.range = 18f;
            l.intensity = 4f;
        }
    }

    IEnumerator GuideToExit()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        while (!exiting && exitDoor != null && objectiveText != null && p != null)
        {
            Vector3 to = exitDoor.transform.position - p.transform.position;
            to.y = 0f;
            Transform view = Camera.main != null ? Camera.main.transform : p.transform;
            Vector3 fwd = view.forward; fwd.y = 0f;
            float angle = Vector3.SignedAngle(fwd, to, Vector3.up);
            string dir = Mathf.Abs(angle) < 35f ? "ahead" : Mathf.Abs(angle) > 135f ? "behind you" : angle > 0f ? "to your right" : "to your left";
            objectiveText.text = completeMessage + "  (" + Mathf.RoundToInt(to.magnitude) + " m " + dir + ")";
            yield return new WaitForSeconds(0.2f);
        }
    }

    public void EnterExit()
    {
        if (!missionComplete || exiting) return;
        StartCoroutine(ExitDream());
    }

    IEnumerator ExitDream()
    {
        exiting = true;
        Debug.Log("EXIT SEQUENCE STARTED");

        // Player is safe once they reach the light.
#if UNITY_2023_1_OR_NEWER
        KeeperAttack[] keepers = FindObjectsByType<KeeperAttack>(FindObjectsSortMode.None);
#else
        KeeperAttack[] keepers = FindObjectsOfType<KeeperAttack>();
#endif
        foreach (KeeperAttack k in keepers)
            k.enabled = false;
#if UNITY_2023_1_OR_NEWER
        foreach (KeeperChase c in FindObjectsByType<KeeperChase>(FindObjectsSortMode.None))
#else
        foreach (KeeperChase c in FindObjectsOfType<KeeperChase>())
#endif
            c.enabled = false;

        if (fadeGroup != null)
        {
            fadeGroup.gameObject.SetActive(true);
            fadeGroup.blocksRaycasts = true;

            while (fadeGroup.alpha < 1f)
            {
                fadeGroup.alpha = Mathf.MoveTowards(fadeGroup.alpha, 1f, Time.unscaledDeltaTime * fadeSpeed);
                yield return null;
            }
        }

        if (!string.IsNullOrWhiteSpace(nextSceneName))
        {
            if (Application.CanStreamedLevelBeLoaded(SceneNames.Resolve(nextSceneName)))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneNames.Resolve(nextSceneName));
                yield break;
            }

            Debug.LogError("Scene '" + nextSceneName + "' is not in File > Build Settings > Scenes In Build. Add it there.");
        }
        else
        {
            Debug.Log("No next scene assigned. Showing Mission Passed.");
        }

        if (objectiveText != null)
            objectiveText.text = "Dream One Complete!";

        if (missionPassedPanel != null)
            missionPassedPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (returnToMenuDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(returnToMenuDelay);
            if (Application.CanStreamedLevelBeLoaded(SceneNames.Resolve(mainMenuSceneName)))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneNames.Resolve(mainMenuSceneName));
            }
        }
    }
}
