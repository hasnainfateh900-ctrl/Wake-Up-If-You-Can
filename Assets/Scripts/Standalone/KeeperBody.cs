using UnityEngine;

// STANDALONE. Builds the Keeper's body in code: a tall, thin, hunched shadow figure with a
// tattered cloak, long arms that hang to its knees and two glowing red eyes.
public static class KeeperBody
{
    public static void Build(Transform root)
    {
        Material skin = Look.Lit(new Color(0.04f, 0.04f, 0.05f), 0.35f);
        Material cloth = Look.Lit(new Color(0.07f, 0.05f, 0.08f), 0.1f);
        Material eye = Look.Glow(new Color(1f, 0.12f, 0.08f), 6f);
        Mesh capsule = Look.Primitive(PrimitiveType.Capsule);
        Mesh sphere = Look.Primitive(PrimitiveType.Sphere);

        Transform visual = new GameObject("KeeperVisual").transform;
        visual.SetParent(root, false);
        visual.localScale = Vector3.one * 0.85f;

        Transform body = Pivot("Body", visual, new Vector3(0, 1.25f, 0));
        Look.Solid("Torso", body, capsule, skin, new Vector3(0, 0.65f, 0), Quaternion.identity, new Vector3(0.55f, 0.75f, 0.4f));
        Look.Solid("Cloak", visual, Look.Cone(12), cloth, new Vector3(0, 0.05f, 0), Quaternion.identity, new Vector3(1.25f, 2.1f, 1.0f));
        Look.Solid("Ribs", body, sphere, cloth, new Vector3(0, 1.1f, 0.05f), Quaternion.identity, new Vector3(0.75f, 0.35f, 0.5f));

        Transform head = Pivot("Head", body, new Vector3(0, 1.5f, 0.05f));
        Look.Solid("Skull", head, sphere, skin, new Vector3(0, 0.28f, 0), Quaternion.identity, new Vector3(0.42f, 0.56f, 0.46f));
        Look.Solid("EyeL", head, sphere, eye, new Vector3(-0.09f, 0.33f, 0.2f), Quaternion.identity, Vector3.one * 0.075f);
        Look.Solid("EyeR", head, sphere, eye, new Vector3(0.09f, 0.33f, 0.2f), Quaternion.identity, Vector3.one * 0.075f);

        Transform armL = Pivot("ArmL", body, new Vector3(-0.4f, 1.3f, 0));
        Transform armR = Pivot("ArmR", body, new Vector3(0.4f, 1.3f, 0));
        foreach (Transform arm in new[] { armL, armR })
        {
            Look.Solid("Arm", arm, capsule, skin, new Vector3(0, -0.8f, 0), Quaternion.identity, new Vector3(0.13f, 0.8f, 0.13f));
            for (int f = -1; f <= 1; f++)
                Look.Solid("Claw", arm, capsule, skin, new Vector3(f * 0.05f, -1.72f, 0.04f), Quaternion.Euler(10f, 0, f * 8f), new Vector3(0.04f, 0.18f, 0.04f));
        }

        Transform legL = Pivot("LegL", visual, new Vector3(-0.17f, 1.25f, 0));
        Transform legR = Pivot("LegR", visual, new Vector3(0.17f, 1.25f, 0));
        foreach (Transform leg in new[] { legL, legR })
            Look.Solid("Leg", leg, capsule, skin, new Vector3(0, -0.62f, 0), Quaternion.identity, new Vector3(0.17f, 0.62f, 0.17f));

        GameObject glow = new GameObject("RedGlow");
        glow.transform.SetParent(body, false);
        glow.transform.localPosition = new Vector3(0, 1.6f, 0.6f);
        Light l = glow.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.15f, 0.1f);
        l.range = 5f;
        l.intensity = 1.6f;

        KeeperLimbs limbs = visual.gameObject.AddComponent<KeeperLimbs>();
        limbs.leftArm = armL; limbs.rightArm = armR; limbs.leftLeg = legL; limbs.rightLeg = legR;
        limbs.head = head; limbs.body = body;
    }

    static Transform Pivot(string name, Transform parent, Vector3 pos)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }
}
