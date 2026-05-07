using UnityEngine;

[DisallowMultipleComponent]
public sealed class FaceCamera : MonoBehaviour
{
    [SerializeField] private bool lockY = true;  
    [SerializeField] private bool invert = false;

    private Camera cam;

    private void Awake()
    {
        cam = Camera.main;
    }

    private void LateUpdate()
    {
        if (cam == null)
            return;

        Vector3 dir = transform.position - cam.transform.position;

        if (lockY)
            dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
            return;

        Quaternion rot = Quaternion.LookRotation(dir);

        if (invert)
            rot *= Quaternion.Euler(0f, 180f, 0f);

        transform.rotation = rot;
    }
}
