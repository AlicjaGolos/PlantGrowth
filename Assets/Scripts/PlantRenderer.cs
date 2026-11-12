using UnityEngine;
using PlantGrowth.Core;
using PlantGrowth.Interpretation;
using PlantGrowth.Meshing;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PlantRenderer : MonoBehaviour
{
    [Header("L-system")]
    [SerializeField] private float angle = 22.5f;
    [SerializeField] private float step = 0.1f;
    [SerializeField, Range(0, 8)] private int iterations = 5;
    [SerializeField] private int seed = 0;

    [Header("Siatka")]
    [SerializeField, Range(3, 12)] private int sides = 6;
    [SerializeField] private float baseRadius = 0.03f;
    [SerializeField, Range(0.3f, 1f)] private float taper = 0.7f;
    [SerializeField] private bool flatShading = true;
    [SerializeField] private Color trunkColor = new Color32(92, 64, 51, 255);
    [SerializeField] private Color tipColor = new Color32(120, 170, 70, 255);

    private MeshFilter meshFilter;
    private bool dirty = true;

    void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
    }

    void OnValidate()
    {
        dirty = true;
    }

    void Update()
    {
        if (!dirty) return;
        dirty = false;
        Regenerate();
    }

    private void Regenerate()
    {
        var lsystem = new LSystem("A")
            .AddRule('A', "[&FA]/////[&FA]///////[&FA]")
            .AddRule('F', "S/////F")
            .AddRule('S', "F");

        var watch = System.Diagnostics.Stopwatch.StartNew();

        var modules = lsystem.Generate(iterations, seed);
        var segments = new TurtleInterpreter().Interpret(modules, angle, step);

        var builder = new MeshBuilder
        {
            Sides = sides,
            BaseRadius = baseRadius,
            Taper = taper,
            FlatShading = flatShading,
            TrunkColor = trunkColor,
            TipColor = tipColor
        };
        Mesh mesh = builder.Build(segments);

        watch.Stop();

        if (meshFilter.sharedMesh != null)
            Destroy(meshFilter.sharedMesh);
        meshFilter.sharedMesh = mesh;

        Debug.Log($"Segments: {segments.Count}, verticles: {mesh.vertexCount}, time: {watch.ElapsedMilliseconds} ms");
    }
}