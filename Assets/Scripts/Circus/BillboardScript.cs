using UnityEngine;

// Keeps a sprite (or name label) facing the camera.
public class BillboardScript : MonoBehaviour
{
    [Tooltip("Only rotate around the Y axis, so the sprite stays upright even if the camera is tilted.")]
    [SerializeField] private bool yAxisOnly = false;

    private Camera cam;

    void Start()
    {
        cam = Camera.main;
    }

    void LateUpdate()
    {
        if (cam == null) return;

        if (yAxisOnly)
        {
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(forward);
        }
        else
        {
            // Match the camera's rotation exactly: flat to the screen, never skewed.
            transform.rotation = cam.transform.rotation;
        }
    }
}