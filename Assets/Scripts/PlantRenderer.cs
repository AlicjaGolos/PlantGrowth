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
    private List<Module> cachedModules;
    private int cachedN = -1;
    private int cachedShown;
    private bool cacheValid = false;
    private PlantSpecies customSpecies;
    private MeshFilter meshFilter;
    private bool dirty = true;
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
    public void SetSeed(int value) { cacheValid = false; seed = value; dirty = true; }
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
        cacheValid = false;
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
        customSpecies = Instantiate(species);
        customSpecies.displayName = "Custom plant";
        customMode = true;
        dirty = true;
    }

    public void MarkDirty()
    {
        cacheValid = false;
        dirty = true;
    }

    private void Regenerate()
    {
        if (customMode && customSpecies == null)
            StartCustom();

        var active = ActiveSpecies;
        if (active == null) return;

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

        var segments = new TurtleInterpreter().Interpret(cachedModules, active.angle, active.step, n, f);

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

        if (n == max && f >= 1f)
            MatureBounds = mesh.bounds;

        watch.Stop();

        if (meshFilter.sharedMesh != null)
            Destroy(meshFilter.sharedMesh);
        meshFilter.sharedMesh = mesh;

        Regenerated?.Invoke(new PlantStats
        {
            Segments = segments.Count,
            Vertices = mesh.vertexCount,
            Milliseconds = watch.Elapsed.TotalMilliseconds,
            IterationsShown = cachedShown,
            Limited = cachedShown < n
        });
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
    }
}