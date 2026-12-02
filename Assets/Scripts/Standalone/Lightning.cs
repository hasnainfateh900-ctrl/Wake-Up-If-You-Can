using System.Collections;
using UnityEngine;

// STANDALONE (v10). Lightning flashes with rolling thunder (Dream II).
public class Lightning : MonoBehaviour
{
    public Light sun;
    public Vector2 interval = new Vector2(10f, 22f);
    float next;

    void Start() { next = Time.time + Random.Range(5f, 9f); }

    void Update()
    {
        if (Time.time < next || Time.timeScale <= 0f) return;
        next = Time.time + Random.Range(interval.x, interval.y);
        StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        float baseSun = sun != null ? sun.intensity : 0f;
        Color baseAmb = RenderSettings.ambientLight;
        for (int i = 0; i < 2; i++)
        {
            if (sun != null) sun.intensity = baseSun + 3.5f;
            RenderSettings.ambientLight = baseAmb + new Color(0.5f, 0.55f, 0.65f);
            yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));
            if (sun != null) sun.intensity = baseSun;
            RenderSettings.ambientLight = baseAmb;
            yield return new WaitForSeconds(Random.Range(0.06f, 0.18f));
        }
        yield return new WaitForSeconds(Random.Range(0.4f, 1.6f));
        ProceduralSfx.Play2D("thunder", 0.85f);
    }
}
