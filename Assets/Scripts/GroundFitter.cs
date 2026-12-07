using UnityEngine;

/// <summary>
/// Dopasowuje postument do wielkości dojrzałej rośliny.
/// Podepnij pod obiekt Ground (płaski cylinder).
/// </summary>
public class GroundFitter : MonoBehaviour
{
    [SerializeField] private PlantRenderer plant;
    [SerializeField] private float margin = 1.4f;
    [SerializeField] private float minDiameter = 1f;
    [SerializeField] private float smoothing = 8f;

    void LateUpdate()
    {
        if (plant == null) return;

        Bounds bounds = plant.MatureBounds;
        float size = Mathf.Max(Mathf.Max(bounds.size.x, bounds.size.z), bounds.size.y * 0.6f);
        float target = Mathf.Max(minDiameter, size * margin);

        Vector3 scale = transform.localScale;
        float t = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        float diameter = Mathf.Lerp(scale.x, target, t);
        transform.localScale = new Vector3(diameter, scale.y, diameter);

        Vector3 root = plant.transform.position;
        transform.position = new Vector3(root.x, transform.position.y, root.z);
    }
}
