using UnityEngine;
using PlantGrowth.Data;
using PlantGrowth.Interpretation;
using PlantGrowth.Meshing;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PlantRenderer : MonoBehaviour
{
    [Header("Plant")]
    [SerializeField] private PlantSpecies species;
    [SerializeField] private bool customMode = false;
    [SerializeField, Range(0, 8)] private int iterations = 5;
    [SerializeField] private int seed = 0;

    [Header("View")]
    [SerializeField, Range(3, 12)] private int sides = 6;
    [SerializeField] private bool flatShading = true;

    private PlantSpecies customSpecies;
    private MeshFilter meshFilter;
    private bool dirty = true;

    public PlantSpecies ActiveSpecies => customMode ? customSpecies : species;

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

    public void SelectSpecies(PlantSpecies newSpecies)
    {
        species = newSpecies;
        customMode = false;
        iterations = newSpecies.maxIterations;
        dirty = true;
    }

    public void StartCustom()
    {
        if (customSpecies != null)
            Destroy(customSpecies);

        customSpecies = Instantiate(species);
        customSpecies.displayName = "Custom plant";
        customMode = true;
        dirty = true;
    }

    public void MarkDirty()
    {
        dirty = true;
    }

    private void Regenerate()
    {
        if (customMode && customSpecies == null)
            StartCustom();

        var active = ActiveSpecies;
        if (active == null) return;

        var watch = System.Diagnostics.Stopwatch.StartNew();

        int n = customMode ? iterations : Mathf.Min(iterations, active.maxIterations);
        var modules = active.CreateLSystem().Generate(n, seed);
        var segments = new TurtleInterpreter().Interpret(modules, active.angle, active.step);

        var builder = new MeshBuilder
        {
            Sides = sides,
            FlatShading = flatShading,
            BaseRadius = active.baseRadius,
            Taper = active.taper,
            TrunkColor = active.trunkColor,
            TipColor = active.tipColor
        };
        Mesh mesh = builder.Build(segments);

        watch.Stop();

        if (meshFilter.sharedMesh != null)
            Destroy(meshFilter.sharedMesh);
        meshFilter.sharedMesh = mesh;

        Debug.Log($"{active.displayName}: segments {segments.Count}, verticles {mesh.vertexCount}, time {watch.ElapsedMilliseconds} ms");
    }

    void OnDestroy()
    {
        if (customSpecies != null)
            Destroy(customSpecies);
    }
}