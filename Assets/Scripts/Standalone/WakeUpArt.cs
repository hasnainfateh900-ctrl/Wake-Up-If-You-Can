using UnityEngine;

// STANDALONE. "Art slots": drop your own models and pictures in here to bring back the
// original look. Anything left empty stays built in code, so the game always runs.
// Open it from the top menu: Wake Up > Art Slots (use your own models).
// The file lives at Assets/Resources/WakeUpArt.asset.
[CreateAssetMenu(fileName = "WakeUpArt", menuName = "Wake Up/Art Slots")]
public class WakeUpArt : ScriptableObject
{
    [Header("The Keeper (the creature model, e.g. the .fbx or prefab from its pack)")]
    public GameObject keeperModel;
    public float keeperScale = 1f;
    public float keeperHeightOffset = 0f;
    [Tooltip("Optional: the Keeper's Animator Controller (needs a bool 'IsRunning'; a trigger 'Attack' is optional).")]
    public RuntimeAnimatorController keeperAnimator;

    [Header("Forest")]
    [Tooltip("Tree prefabs from your forest pack. Each tree is picked at random.")]
    public GameObject[] treeModels = new GameObject[0];
    public Vector2 treeScaleRange = new Vector2(0.8f, 1.3f);
    [Tooltip("Optional: bushes, ferns, grass clumps. You walk through these.")]
    public GameObject[] plantModels = new GameObject[0];
    public Vector2 plantScaleRange = new Vector2(0.8f, 1.4f);
    [Tooltip("Optional: the ground texture (e.g. the terrain's dirt / leaves texture).")]
    public Texture2D groundTexture;
    public float groundTiling = 1f;

    [Header("Memories")]
    [Tooltip("The memory crystal model (e.g. from Crystalsv01).")]
    public GameObject crystalModel;
    public float crystalScale = 1f;

    [Header("Player (optional - replaces the character you customise)")]
    public GameObject playerModel;
    public float playerScale = 1f;

    [Header("Main menu")]
    [Tooltip("The original menu background picture. Replaces the 3D forest behind the menu.")]
    public Texture2D menuBackground;

    [Header("Cutscene videos (optional - e.g. clips you made with an AI video tool)")]
    [Tooltip("Plays instead of the built-in opening cutscene (before Dream I).")]
    public UnityEngine.Video.VideoClip prologueVideo;
    [Tooltip("Plays instead of the built-in hospital wake-up scene at the end.")]
    public UnityEngine.Video.VideoClip endingVideo;
    [Tooltip("The Keeper and the player talking after the boss fight (then the final choice appears).")]
    public UnityEngine.Video.VideoClip keeperTalkVideo;
    [Tooltip("Plays instead of the built-in 'weeks later - living better' epilogue.")]
    public UnityEngine.Video.VideoClip livingBetterVideo;

    public static WakeUpArt Get()
    {
        return Resources.Load<WakeUpArt>("WakeUpArt");
    }

    public static bool Has(GameObject[] list)
    {
        if (list == null) return false;
        foreach (GameObject g in list) if (g != null) return true;
        return false;
    }

    public static GameObject Pick(GameObject[] list, System.Random rng)
    {
        for (int tries = 0; tries < 10; tries++)
        {
            GameObject g = list[rng.Next(list.Length)];
            if (g != null) return g;
        }
        foreach (GameObject g in list) if (g != null) return g;
        return null;
    }

    // Places a copy of a model. stripColliders removes its colliders right away, so it never
    // blocks the player or the Keeper's walking map (used for plants, crystals, characters).
    public static GameObject Spawn(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation, float scale, bool stripColliders, bool worldSpace = true)
    {
        GameObject go = Instantiate(prefab, parent);
        if (worldSpace) { go.transform.position = position; go.transform.rotation = rotation; }
        else { go.transform.localPosition = position; go.transform.localRotation = rotation; }
        go.transform.localScale = prefab.transform.localScale * scale;
        if (stripColliders)
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                DestroyImmediate(c);
        return go;
    }
}
