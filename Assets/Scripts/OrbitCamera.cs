using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class OrbitCamera : MonoBehaviour
{
    [SerializeField] private PlantRenderer target;
    [SerializeField] private float distance = 6f;
    [SerializeField] private float minDistance = 1f;
    [SerializeField] private float maxDistance = 30f;
    [SerializeField] private float rotateSpeed = 0.2f;
    [SerializeField] private float zoomStep = 0.1f;
    [SerializeField] private UIDocument uiDocument;


    private bool IsPointerOverUI(Vector2 screenPosition)
    {
        if (uiDocument == null) return false;
        var panel = uiDocument.rootVisualElement?.panel;
        if (panel == null) return false;

        Vector2 flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(panel, flipped);
        return panel.Pick(panelPosition) != null;
    }
    private float yaw = 0f;
    private float pitch = 20f;

    void LateUpdate()
    {
        var mouse = Mouse.current;
        if (mouse != null)
        {
            bool overUI = IsPointerOverUI(mouse.position.ReadValue());

            if (!overUI && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * rotateSpeed;
                pitch -= delta.y * rotateSpeed;
                pitch = Mathf.Clamp(pitch, -10f, 85f);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (!overUI && scroll != 0f)
            {
                distance *= 1f - Mathf.Sign(scroll) * zoomStep;
                distance = Mathf.Clamp(distance, minDistance, maxDistance);
            }
        }

        Vector3 focus = target != null
            ? target.transform.TransformPoint(target.MatureBounds.center)
            : Vector3.zero;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = focus - rotation * Vector3.forward * distance;
        transform.LookAt(focus);
    }
}