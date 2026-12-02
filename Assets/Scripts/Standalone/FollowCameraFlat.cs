using UnityEngine;

// STANDALONE.
// Keeps a particle emitter above the camera so leaves / ash / motes are always around you.
public class FollowCameraFlat : MonoBehaviour
{
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 p = cam.transform.position;
        transform.position = new Vector3(p.x, ForestBuilder.Height(p.x, p.z), p.z);
    }
}
