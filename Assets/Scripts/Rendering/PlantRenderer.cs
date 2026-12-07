using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using PlantGrowth.Core;
using PlantGrowth.Data;
using PlantGrowth.Interpretation;
using PlantGrowth.Meshing;

namespace PlantGrowth.Rendering
{
    /// <summary>
    /// Runs the whole pipeline (L-system → turtle → mesh) for the selected species and
    /// growth time, and shows the result on this object. Rebuilds only when something changed.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class PlantRenderer : MonoBehaviour
    {
        /// <summary>Statistics of one rebuild, sent with the <see cref="Regenerated"/> event.</summary>
        public struct PlantStats
        {
            public int Segments;
            public int Vertices;
            public double Milliseconds;
            public int IterationsShown;
            public bool Limited;
        }

        /// <summary>Upper limit of modules; protects the application from freezing.</summary>
        public const int MaxModules = 200000;

        [Header("Plant")]
        [SerializeField, Tooltip("Species shown when the application starts.")]
        private PlantSpecies species;

        [SerializeField, Tooltip("Edit a copy of the species instead of the preset.")]
        private bool customMode = false;

        [SerializeField, Range(0f, 8f), Tooltip("Model time: number of iterations, may be fractional.")]
        private float growthTime = 5f;

        [SerializeField, Tooltip("Random seed for stochastic rules.")]
        private int seed = 0;

        [Header("View")]
        [SerializeField, Range(3, 12), Tooltip("Number of faces of each branch cylinder.")]
        private int sides = 6;

        [SerializeField, Tooltip("Flat faces (low poly) instead of smooth shading.")]
        private bool flatShading = true;

        [SerializeField, Tooltip("Newly created parts grow gradually instead of appearing at once.")]
        private bool smoothGrowth = true;

        [SerializeField]
        private bool showLeaves = true;

        private readonly TurtleInterpreter interpreter = new TurtleInterpreter();
        private readonly MeshBuilder builder = new MeshBuilder();

        private MeshFilter meshFilter;
        private Mesh mesh;
        private PlantSpecies customSpecies;
        private bool dirty = true;
        private bool boundsDirty = true;

        // Modules of the current stage; rebuilt only when the stage or the species changes.
        private List<Module> cachedModules;
        private int cachedIterations = -1;
        private int cachedShown;
        private bool cacheValid = false;

        /// <summary>Raised after every rebuild of the plant.</summary>
        public event Action<PlantStats> Regenerated;

        public PlantSpecies ActiveSpecies => customMode ? customSpecies : species;
        public bool IsCustom => customMode;
        public float GrowthTime => growthTime;
        public int Seed => seed;
        public int Sides => sides;
        public bool FlatShading => flatShading;
        public bool SmoothGrowth => smoothGrowth;
        public bool ShowLeaves => showLeaves;

        /// <summary>Bounds of the fully grown plant in local space (for the camera and ground).</summary>
        public Bounds MatureBounds { get; private set; }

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

        void OnDestroy()
        {
            if (customSpecies != null)
                Destroy(customSpecies);
            if (mesh != null)
                Destroy(mesh);
        }

        /// <summary>Shows a preset species as a fully grown plant.</summary>
        public void SelectSpecies(PlantSpecies newSpecies)
        {
            species = newSpecies;
            customMode = false;
            growthTime = newSpecies.maxIterations;
            InvalidateShape();
        }

        /// <summary>
        /// Switches to custom mode using a copy of the current preset. The copy lives only in
        /// memory, so edits never change the preset asset.
        /// </summary>
        public void StartCustom()
        {
            if (customSpecies != null)
                Destroy(customSpecies);

            customSpecies = Instantiate(species);
            customSpecies.displayName = "Custom plant";
            customMode = true;
            InvalidateShape();
        }

        /// <summary>Call after editing the active species so that the plant is regenerated.</summary>
        public void MarkDirty()
        {
            InvalidateShape();
        }

        public void SetGrowthTime(float value)
        {
            int oldStage = Mathf.FloorToInt(growthTime);
            growthTime = value;

            // Stepped growth changes only when a new stage is reached.
            if (smoothGrowth || Mathf.FloorToInt(value) != oldStage)
                dirty = true;
        }

        public void SetSeed(int value)
        {
            seed = value;
            InvalidateShape();
        }

        public void SetSides(int value) { sides = value; dirty = true; }
        public void SetFlatShading(bool value) { flatShading = value; dirty = true; }
        public void SetSmoothGrowth(bool value) { smoothGrowth = value; dirty = true; }
        public void SetShowLeaves(bool value) { showLeaves = value; dirty = true; }

        /// <summary>The shape of the plant changed: drop cached modules and recompute bounds.</summary>
        private void InvalidateShape()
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

            // Done before the stopwatch so that it does not distort the statistics.
            if (boundsDirty)
            {
                UpdateMatureBounds(active);
                boundsDirty = false;
            }

            var watch = Stopwatch.StartNew();

            GetStage(active.maxIterations, out int iterations, out float newestGrowth);

            if (!cacheValid || cachedIterations != iterations)
            {
                var lsystem = active.CreateLSystem();
                cachedModules = lsystem.Generate(iterations, seed, MaxModules);
                cachedShown = lsystem.LastIterationCount;
                cachedIterations = iterations;
                cacheValid = true;
            }

            var segments = interpreter.Interpret(cachedModules, active.angle, active.step, iterations, newestGrowth);

            ConfigureBuilder(active);
            builder.Build(segments, mesh, interpreter.Leaves);

            watch.Stop();

            Regenerated?.Invoke(new PlantStats
            {
                Segments = segments.Count,
                Vertices = mesh.vertexCount,
                Milliseconds = watch.Elapsed.TotalMilliseconds,
                IterationsShown = cachedShown,
                Limited = cachedShown < iterations
            });
        }

        /// <summary>
        /// Splits the growth time into the iteration to build and the growth (0–1) of the
        /// modules created in that iteration. In stepped mode the newest modules are always full.
        /// </summary>
        private void GetStage(int maxIterations, out int iterations, out float newestGrowth)
        {
            if (smoothGrowth && growthTime < maxIterations)
            {
                iterations = Mathf.Clamp(Mathf.FloorToInt(growthTime) + 1, 0, maxIterations);
                newestGrowth = growthTime - Mathf.Floor(growthTime);
            }
            else
            {
                iterations = Mathf.Clamp(Mathf.FloorToInt(growthTime), 0, maxIterations);
                newestGrowth = 1f;
            }
        }

        private void ConfigureBuilder(PlantSpecies active)
        {
            float progress = active.maxIterations > 0 ? growthTime / active.maxIterations : 1f;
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
        }

        /// <summary>
        /// Computes the bounds of the fully grown plant from its segments only (no mesh),
        /// so the camera and ground can be framed before the plant has grown.
        /// </summary>
        private void UpdateMatureBounds(PlantSpecies active)
        {
            int max = active.maxIterations;
            List<Module> modules = (cacheValid && cachedIterations == max)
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
    }
}
