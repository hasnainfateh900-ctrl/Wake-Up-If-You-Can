using UnityEngine;

// STANDALONE (v10). Makes a light breathe slowly (the Dream III clearing).
public class LightPulse : MonoBehaviour
{
    public float amount = 0.45f, speed = 0.9f;
    Light l; float baseIntensity;
    void Start() { l = GetComponent<Light>(); if (l != null) baseIntensity = l.intensity; }
    void Update() { if (l != null) l.intensity = baseIntensity * (1f + Mathf.Sin(Time.time * speed) * amount); }
}
