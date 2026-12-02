using UnityEngine;

// NEW. A simple stylised body for the player, built from primitives in the colours chosen
// on the Character screen (Normal or Basic style, skin tone, outfit colour).
// Fixes the "invisible player" problem: before, the third-person camera followed nothing.
// - Added automatically by ThirdPersonDreamController if the Player has no model of its own.
// - Arms and legs swing while walking/running.
// - "Shadow" version (darker, still) is used in Dream 3 when the Keeper is revealed as you.
public class PlayerAvatar : MonoBehaviour
{
    public bool shadowVersion = false;
    public float swingAmount = 32f;

    private Transform leftLeg, rightLeg, leftArm, rightArm;
    private Vector3 lastPosition;
    private float walkCycle;

    void Start()
    {
        Build();
        lastPosition = transform.position;
    }

    void Build()
    {
        Color skin = CharacterSettings.SkinTones[CharacterSettings.Skin];
        Color outfit = CharacterSettings.OutfitColors[CharacterSettings.Outfit];
        bool basic = CharacterSettings.Style == CharacterSettings.StyleBasic;
        Color legs = basic ? outfit : CharacterSettings.TrouserColor;
        Color head = basic ? outfit : skin;
        Color hands = basic ? outfit : skin;

        if (shadowVersion)
        {
            skin *= 0.25f; outfit *= 0.25f; legs *= 0.25f; head *= 0.25f; hands *= 0.25f;
        }

        Transform root = new GameObject("Avatar").transform;
        root.SetParent(transform, false);

        leftLeg = Limb(root, "Left Leg", new Vector3(-0.12f, 0.84f, 0f), new Vector3(0.2f, 0.42f, 0.2f), legs);
        rightLeg = Limb(root, "Right Leg", new Vector3(0.12f, 0.84f, 0f), new Vector3(0.2f, 0.42f, 0.2f), legs);
        Part(root, "Torso", PrimitiveType.Capsule, new Vector3(0f, 1.18f, 0f), new Vector3(0.5f, 0.38f, 0.32f), outfit);
        leftArm = Limb(root, "Left Arm", new Vector3(-0.34f, 1.48f, 0f), new Vector3(0.14f, 0.32f, 0.14f), outfit);
        rightArm = Limb(root, "Right Arm", new Vector3(0.34f, 1.48f, 0f), new Vector3(0.14f, 0.32f, 0.14f), outfit);
        Part(leftArm, "Left Hand", PrimitiveType.Sphere, new Vector3(0f, -0.66f, 0f), Vector3.one * 0.13f, hands);
        Part(rightArm, "Right Hand", PrimitiveType.Sphere, new Vector3(0f, -0.66f, 0f), Vector3.one * 0.13f, hands);
        Part(root, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.74f, 0f), Vector3.one * 0.34f, head);

        if (!basic)
        {
            // simple hair cap so Normal reads as a person, not a mannequin
            Part(root, "Hair", PrimitiveType.Sphere, new Vector3(0f, 1.80f, -0.02f), new Vector3(0.36f, 0.24f, 0.36f), shadowVersion ? Color.black : new Color(0.08f, 0.06f, 0.05f, 1f));
        }
    }

    // A pivot at the hip/shoulder with the limb hanging below it, so it swings naturally.
    Transform Limb(Transform parent, string name, Vector3 pivotPos, Vector3 scale, Color color)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pivotPos;
        Part(pivot, name + " Mesh", PrimitiveType.Capsule, new Vector3(0f, -scale.y, 0f), scale, color);
        return pivot;
    }

    static void Part(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);   // the CharacterController is the only collider
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;

        Renderer r = go.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (r != null && shader != null)
        {
            Material m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
            r.material = m;
        }
    }

    void Update()
    {
        if (leftLeg == null || shadowVersion || Time.deltaTime <= 0f) return;

        Vector3 delta = transform.position - lastPosition;
        delta.y = 0f;
        float speed = delta.magnitude / Time.deltaTime;
        lastPosition = transform.position;

        float amount = Mathf.Clamp01(speed / 6f);
        walkCycle += Time.deltaTime * Mathf.Lerp(4f, 11f, amount);
        float swing = Mathf.Sin(walkCycle) * swingAmount * amount;

        leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        leftArm.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 0f);
        rightArm.localRotation = Quaternion.Euler(swing * 0.8f, 0f, 0f);
    }
}
