using UnityEngine;
using System.Collections;

// A memory figure that drifts upward and fades away when released.
// FIXES:
//  - The fade never showed in URP: Lit materials are Opaque, so changing alpha did nothing
//    and the figure just popped out of existence at the end. Materials are now switched
//    to Transparent at the moment of release (URP Lit/Unlit and Built-in Standard).
//  - rend.materials was called every frame, which creates new material copies each frame
//    (memory leak + lag). Materials are now cached once.
//  - Calling ReleaseFigure() before Start() ran caused a NullReferenceException. Setup
//    moved to Awake().
//  - The same figure could be released twice (double counting / restarting the fade).
//    Added a guard and colliders are turned off once released.
//  - Drift starts from where the figure is at release time, not where it spawned.
//  - The crystals' glow lights now fade out with them (before, the light stayed behind
//    floating in the air after the crystal vanished).
public class DreamFigure : MonoBehaviour
{
    public float fadeDuration = 2f;
    public float driftDistance = 1.5f;

    public bool IsReleased { get; private set; }

    private Material[] cachedMaterials;
    private Light[] glowLights;
    private float[] glowIntensities;
    private Vector3 startingPosition;

    private void Awake()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        System.Collections.Generic.List<Material> mats = new System.Collections.Generic.List<Material>();
        foreach (Renderer r in renderers)
            mats.AddRange(r.materials); // instanced once, per figure
        cachedMaterials = mats.ToArray();

        glowLights = GetComponentsInChildren<Light>();
        glowIntensities = new float[glowLights.Length];
        for (int i = 0; i < glowLights.Length; i++)
            glowIntensities[i] = glowLights[i].intensity;
    }

    public void ReleaseFigure()
    {
        if (IsReleased) return;
        IsReleased = true;

        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        startingPosition = transform.position;

        foreach (Material m in cachedMaterials)
            MakeTransparent(m);

        StartCoroutine(DriftAndFade());
    }

    private IEnumerator DriftAndFade()
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / fadeDuration);

            transform.position = startingPosition + Vector3.up * driftDistance * progress;
            SetAlpha(1f - progress);
            for (int i = 0; i < glowLights.Length; i++)
                if (glowLights[i] != null) glowLights[i].intensity = glowIntensities[i] * (1f - progress);

            yield return null;
        }

        gameObject.SetActive(false);
    }

    private void SetAlpha(float alpha)
    {
        foreach (Material mat in cachedMaterials)
        {
            if (mat == null) continue;

            if (mat.HasProperty("_BaseColor"))
            {
                Color color = mat.GetColor("_BaseColor");
                color.a = alpha;
                mat.SetColor("_BaseColor", color);
            }
            else if (mat.HasProperty("_Color"))
            {
                Color color = mat.GetColor("_Color");
                color.a = alpha;
                mat.SetColor("_Color", color);
            }
        }
    }

    // Switch a material to alpha-blended transparency at runtime.
    private static void MakeTransparent(Material mat)
    {
        if (mat == null) return;

        if (mat.HasProperty("_Surface")) // URP Lit / Simple Lit / Unlit
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
        }
        else if (mat.HasProperty("_Mode")) // Built-in Standard
        {
            mat.SetFloat("_Mode", 2f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }

        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);

        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
