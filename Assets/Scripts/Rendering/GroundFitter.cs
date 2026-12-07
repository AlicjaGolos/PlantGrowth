using UnityEngine;

namespace PlantGrowth.Rendering
{
    /// <summary>
    /// Scales the ground disc to the size of the fully grown plant.
    /// Attach to a flat cylinder placed under the plant.
    /// </summary>
    public class GroundFitter : MonoBehaviour
    {
        [SerializeField] private PlantRenderer plant;

        [SerializeField, Tooltip("Diameter relative to the plant size.")]
        private float margin = 1.4f;

        [SerializeField, Tooltip("Share of the plant height taken into account for tall, narrow plants.")]
        private float heightFactor = 0.6f;

        [SerializeField, Tooltip("Smallest allowed diameter.")]
        private float minDiameter = 0.2f;

        [SerializeField, Tooltip("How quickly the ground follows a new size.")]
        private float smoothing = 8f;

        void LateUpdate()
        {
            if (plant == null) return;

            Bounds bounds = plant.MatureBounds;
            float width = Mathf.Max(bounds.size.x, bounds.size.z);
            float size = Mathf.Max(width, bounds.size.y * heightFactor);
            float target = Mathf.Max(minDiameter, size * margin);

            // Exponential smoothing: the same share of the remaining distance per second,
            // independent of the frame rate.
            float t = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            Vector3 scale = transform.localScale;
            float diameter = Mathf.Lerp(scale.x, target, t);
            transform.localScale = new Vector3(diameter, scale.y, diameter);

            Vector3 root = plant.transform.position;
            transform.position = new Vector3(root.x, transform.position.y, root.z);
        }
    }
}
