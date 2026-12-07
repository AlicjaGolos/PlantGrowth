using System.Collections.Generic;
using PlantGrowth.Data;
using PlantGrowth.Interpretation;
using PlantGrowth.Meshing;
using UnityEngine;
using PlantGrowth.Core;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PlantRenderer : MonoBehaviour
{
    public struct PlantStats
    {
        public int Segments;
        public int Vertices;
        public double Milliseconds;
        public int IterationsShown;
        public bool Limited;
    }

    public const int MaxModules = 200000;
    private bool boundsDirty = true;

    public event System.Action<PlantStats> Regenerated;

    [Header("Plant")]
    [SerializeField] private PlantSpecies species;
    [SerializeField] private bool customMode = false;
    [SerializeField, Range(0f, 8f)] private float growthTime = 5f;
    [SerializeField] private int seed = 0;

    [Header("View")]
    [SerializeField, Range(3, 12)] private int sides = 6;
    [SerializeField] private bool flatShading = true;
    [SerializeField] private bool smoothGrowth = true;
    [SerializeField] private bool showLeaves = true;

    public bool ShowLeaves => showLeaves;
    public void SetShowLeaves(bool value) { showLeaves = value; dirty = true; }
    private List<Module> cachedModules;
    private int cachedN = -1;
    private int cachedShown;
    private bool cacheValid = false;
    private PlantSpecies customSpecies;
    private MeshFilter meshFilter;
    private bool dirty = true;
    private readonly TurtleInterpreter interpreter = new TurtleInterpreter();
    private readonly MeshBuilder builder = new MeshBuilder();
    private Mesh mesh;
    public PlantSpecies ActiveSpecies => customMode ? customSpecies : species;
    public bool IsCustom => customMode;
    public int Seed => seed;
    public int Sides => sides;
    public bool FlatShading => flatShading;
    public float GrowthTime => growthTime;
    public bool SmoothGrowth => smoothGrowth;
    public Bounds MatureBounds { get; private set; }
    public void SetGrowthTime(float value)
    {
        int oldStage = Mathf.FloorToInt(growthTime);
        growthTime = value;
        if (smoothGrowth || Mathf.FloorToInt(value) != oldStage)
            dirty = true;
    }
    public void SetSeed(int value) { cacheValid = false; boundsDirty = true; seed = value; dirty = true; }
    public void SetSides(int value) { sides = value; dirty = true; }
    public void SetFlatShading(bool value) { flatShading = value; dirty = true; }
    void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        mesh = new Mesh { name = "Plant" };
        meshFilter.sharedMesh = mesh;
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
        cacheValid = false;
        boundsDirty = true;
        species = newSpecies;
        customMode = false;
        growthTime = newSpecies.maxIterations;
        dirty = true;
    }

    public void StartCustom()
    {
        if (customSpecies != null)
            Destroy(customSpecies);
        cacheValid = false;
        boundsDirty = true;
        customSpecies = Instantiate(species);
        customSpecies.displayName = "Custom plant";
        customMode = true;
        dirty = true;
    }

    public void MarkDirty()
    {
        cacheValid = false;
        boundsDirty = true;
        dirty = true;
    }

    private void Regenerate()
    {
        if (customMode && customSpecies == null)
            StartCustom();

        var active = ActiveSpecies;
        if (active == null) return;

        if (boundsDirty)
        {
            UpdateMatureBounds(active);
            boundsDirty = false;
        }

        var watch = System.Diagnostics.Stopwatch.StartNew();

        int max = active.maxIterations;
        int n;
        float f;
        if (smoothGrowth && growthTime < max)
        {
            n = Mathf.Clamp(Mathf.FloorToInt(growthTime) + 1, 0, max);
            f = growthTime - Mathf.Floor(growthTime);
        }
        else
        {
            n = Mathf.Clamp(Mathf.FloorToInt(growthTime), 0, max);
            f = 1f;
        }

        if (!cacheValid || cachedN != n)
        {
            var lsystem = active.CreateLSystem();
            cachedModules = lsystem.Generate(n, seed, MaxModules);
            cachedShown = lsystem.LastIterationCount;
            cachedN = n;
            cacheValid = true;
        }

        var segments = interpreter.Interpret(cachedModules, active.angle, active.step, n, f);
        float progress = max > 0 ? growthTime / max : 1f;
        float leafScale = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(active.leafStart, 1f, progress));

        builder.Sides = sides;
        builder.FlatShading = flatShading;
        builder.BaseRadius = active.baseRadius;
        builder.Taper = active.taper;
        builder.TrunkColor = active.trunkColor;
        builder.TipColor = active.tipColor;
        builder.LeafSize = active.leafSize;
        builder.LeafWidth = active.leafWidth;
        builder.LeafTilt = active.leafTilt;
        builder.LeafColor = active.leafColor;
        builder.LeafScale = showLeaves ? leafScale : 0f;
        builder.Build(segments, mesh, interpreter.Leaves);


        watch.Stop();

        Regenerated?.Invoke(new PlantStats
        {
            Segments = segments.Count,
            Vertices = mesh.vertexCount,
            Milliseconds = watch.Elapsed.TotalMilliseconds,
            IterationsShown = cachedShown,
            Limited = cachedShown < n
        });
    }

    /// <summary>
    /// Computes the bounds of the fully grown plant from its segments only (no mesh),
    /// so the camera and ground can be framed before the plant has grown.
    /// </summary>
    private void UpdateMatureBounds(PlantSpecies active)
    {
        int max = active.maxIterations;
        List<Module> modules = (cacheValid && cachedN == max)
            ? cachedModules
            : active.CreateLSystem().Generate(max, seed, MaxModules);

        var segments = interpreter.Interpret(modules, active.angle, active.step);
        if (segments.Count == 0)
        {
            MatureBounds = new Bounds(Vector3.zero, Vector3.one * 0.1f);
            return;
        }

        var bounds = new Bounds(segments[0].Start, Vector3.zero);
        foreach (var segment in segments)
        {
            bounds.Encapsulate(segment.Start);
            bounds.Encapsulate(segment.End);
        }
        bounds.Expand(active.leafSize * 2f);
        MatureBounds = bounds;
    }

    public void SetSmoothGrowth(bool value)
    {
        smoothGrowth = value;
        dirty = true;
    }
    void OnDestroy()
    {
        if (customSpecies != null)
            Destroy(customSpecies);
        if (mesh != null)
            Destroy(mesh);
    }
}