using UnityEngine;
using PlantGrowth.Data;
using PlantGrowth.Interpretation;
using PlantGrowth.Meshing;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PlantRenderer : MonoBehaviour
{
    public struct PlantStats
    {
        public int Segments;
        public int Vertices;
        public long Milliseconds;
        public int IterationsShown;
        public bool Limited;
    }

    private const int MaxModules = 200000;

    public event System.Action<PlantStats> Regenerated;

    [Header("Plant")]
    [SerializeField] private PlantSpecies species;
    [SerializeField] private bool customMode = false;
    [SerializeField, Range(0f, 8f)] private float growthTime = 5f;
    [SerializeField] private int seed = 0;

    [Header("View")]
    [SerializeField, Range(3, 12)] private int sides = 6;
    [SerializeField] private bool flatShading = true;

    private PlantSpecies customSpecies;
    private MeshFilter meshFilter;
    private bool dirty = true;

    public PlantSpecies ActiveSpecies => customMode ? customSpecies : species;
    public bool IsCustom => customMode;
    public int Seed => seed;
    public int Sides => sides;
    public bool FlatShading => flatShading;
    public float GrowthTime => growthTime;
    public Bounds MatureBounds { get; private set; }
    public void SetGrowthTime(float value)
    {
        int oldStage = Mathf.FloorToInt(growthTime);
        growthTime = value;
        if (Mathf.FloorToInt(value) != oldStage)
            dirty = true;
    }
    public void SetSeed(int value) { seed = value; dirty = true; }
    public void SetSides(int value) { sides = value; dirty = true; }
    public void SetFlatShading(bool value) { flatShading = value; dirty = true; }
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
        growthTime = newSpecies.maxIterations;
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

        int n = Mathf.Clamp(Mathf.FloorToInt(growthTime), 0, active.maxIterations);
        var lsystem = active.CreateLSystem();
        var modules = lsystem.Generate(n, seed, MaxModules);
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

        if (n == active.maxIterations)
            MatureBounds = mesh.bounds;

        watch.Stop();

        if (meshFilter.sharedMesh != null)
            Destroy(meshFilter.sharedMesh);
        meshFilter.sharedMesh = mesh;

        Debug.Log($"{active.displayName}: segments {segments.Count}, vertices {mesh.vertexCount}, time {watch.ElapsedMilliseconds} ms");

        Regenerated?.Invoke(new PlantStats
        {
            Segments = segments.Count,
            Vertices = mesh.vertexCount,
            Milliseconds = watch.ElapsedMilliseconds,
            IterationsShown = lsystem.LastIterationCount,
            Limited = lsystem.LastIterationCount < n
        });
    }

    void OnDestroy()
    {
        if (customSpecies != null)
            Destroy(customSpecies);
    }
}