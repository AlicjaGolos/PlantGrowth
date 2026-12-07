using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace PlantGrowth.Rendering
{
    /// <summary>
    /// Orbit camera around the plant. Rotates with the right mouse button, zooms with the wheel
    /// and automatically frames the fully grown plant whenever its size changes.
    /// Mouse input over the user interface is ignored.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class OrbitCamera : MonoBehaviour
    {
        private const float MinPitch = -10f;
        private const float MaxPitch = 85f;

        [SerializeField] private PlantRenderer target;
        [SerializeField] private UIDocument uiDocument;

        [Header("Distance")]
        [SerializeField] private float minDistance = 0.5f;
        [SerializeField] private float maxDistance = 30f;

        [SerializeField, Tooltip("Extra space around the plant when framing it.")]
        private float fitMargin = 1.1f;

        [Header("Input")]
        [SerializeField] private float rotateSpeed = 0.2f;

        [SerializeField, Tooltip("Share of the distance changed by one wheel step.")]
        private float zoomStep = 0.1f;

        [Header("Motion")]
        [SerializeField, Tooltip("How quickly the camera follows a new framing.")]
        private float smoothing = 6f;

        private Camera cam;
        private float yaw = 0f;
        private float pitch = 20f;
        private float distance = 6f;
        private float targetDistance = 6f;
        private Vector3 focus;
        private Bounds lastBounds;
        private bool initialized = false;

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        void LateUpdate()
        {
            if (target == null) return;

            Bounds bounds = target.MatureBounds;
            Vector3 targetFocus = target.transform.TransformPoint(bounds.center);

            if (!initialized || bounds != lastBounds)
            {
                lastBounds = bounds;
                targetDistance = FitDistance(bounds);

                if (!initialized)
                {
                    distance = targetDistance;
                    focus = targetFocus;
                    initialized = true;
                }
            }

            HandleInput();

            float t = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            distance = Mathf.Lerp(distance, targetDistance, t);
            focus = Vector3.Lerp(focus, targetFocus, t);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = focus - rotation * Vector3.forward * distance;
            transform.LookAt(focus);
        }

        private void HandleInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            bool overUI = IsPointerOverUI(mouse.position.ReadValue());

            if (!overUI && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * rotateSpeed;
                pitch = Mathf.Clamp(pitch - delta.y * rotateSpeed, MinPitch, MaxPitch);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (!overUI && scroll != 0f)
            {
                targetDistance *= 1f - Mathf.Sign(scroll) * zoomStep;
                targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
            }
        }

        /// <summary>Distance at which a sphere enclosing the bounds fits inside the camera view.</summary>
        private float FitDistance(Bounds bounds)
        {
            float radius = bounds.extents.magnitude;
            float verticalFov = cam.fieldOfView;
            float horizontalFov = Camera.VerticalToHorizontalFieldOfView(verticalFov, cam.aspect);
            float halfFov = Mathf.Min(verticalFov, horizontalFov) * 0.5f * Mathf.Deg2Rad;

            float fit = radius / Mathf.Sin(halfFov) * fitMargin;
            return Mathf.Clamp(fit, minDistance, maxDistance);
        }

        private bool IsPointerOverUI(Vector2 screenPosition)
        {
            if (uiDocument == null) return false;
            var panel = uiDocument.rootVisualElement?.panel;
            if (panel == null) return false;

            // The mouse measures from the bottom-left corner, the UI from the top-left one.
            Vector2 flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(panel, flipped);
            return panel.Pick(panelPosition) != null;
        }
    }
}
