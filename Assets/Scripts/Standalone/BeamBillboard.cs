using UnityEngine;

// STANDALONE.
// Turns a tall quad around its own axis so the light shaft always faces the camera.
public class BeamBillboard : MonoBehaviour
{
    public Vector3 axis = Vector3.up;

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 toCam = cam.transform.position - transform.position;
        Vector3 flat = Vector3.ProjectOnPlane(toCam, axis);
        if (flat.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.LookRotation(-flat.normalized, axis);
    }
}
