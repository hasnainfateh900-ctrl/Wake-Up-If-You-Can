using UnityEngine;

// STANDALONE.
// Gentle float and spin for crystals.
public class Bob : MonoBehaviour
{
    public float height = 0.25f, speed = 1.2f, spin = 20f;
    Vector3 start; float phase;

    void Start() { start = transform.localPosition; phase = Random.value * 10f; }

    void Update()
    {
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * speed + phase) * height;
        transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.Self);
    }
}
