using UnityEngine;
using UnityEngine.InputSystem;

public class OrbitCamera : MonoBehaviour
{
    [SerializeField] private Renderer target;
    [SerializeField] private float distance = 6f;
    [SerializeField] private float minDistance = 1f;
    [SerializeField] private float maxDistance = 30f;
    [SerializeField] private float rotateSpeed = 0.2f;
    [SerializeField] private float zoomStep = 0.1f;

    private float yaw = 0f;
    private float pitch = 20f;

    void LateUpdate()
    {
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * rotateSpeed;
                pitch -= delta.y * rotateSpeed;
                pitch = Mathf.Clamp(pitch, -10f, 85f);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f)
            {
                distance *= 1f - Mathf.Sign(scroll) * zoomStep;
                distance = Mathf.Clamp(distance, minDistance, maxDistance);
            }
        }

        Vector3 focus = target != null ? target.bounds.center : Vector3.zero;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = focus - rotation * Vector3.forward * distance;
        transform.LookAt(focus);
    }
}