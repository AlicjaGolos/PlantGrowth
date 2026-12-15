using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using PlantGrowth.Data;
using PlantGrowth.Interpretation;
using PlantGrowth.Meshing;
using PlantGrowth.Rendering;
using Debug = UnityEngine.Debug;

namespace PlantGrowth.Diagnostics
{
    /// <summary>
    /// Performance benchmark. Measures generation cost for every species and iteration,
    /// then plays the growth animation in stepped and smooth mode and records frame times.
    /// Results are saved as CSV files in a "Benchmarks" folder next to the project or executable.
    /// </summary>
    public class Benchmark : MonoBehaviour
    {
        // Semicolon and decimal comma so that the files open directly in Polish Excel.
        private const char Separator = ';';
        private static readonly CultureInfo Numbers = new CultureInfo("pl-PL");

        private const float AnimationSpeed = 2f;

        // Fixed measurement conditions, independent of the current UI state,
        // so that separate runs measure exactly the same plants.
        private const int BenchmarkSeed = 0;
        private const int BenchmarkSides = 6;

        [SerializeField] private PlantRenderer plant;
        [SerializeField] private GrowthAnimator animator;

        [SerializeField, Tooltip("Number of measured repetitions per generation test.")]
        private int repetitions = 10;

        public bool IsRunning { get; private set; }

        /// <summary>Starts the benchmark. Progress messages and the output folder are reported via callbacks.</summary>
        public void Run(List<PlantSpecies> species, Action<string> onProgress, Action<string> onFinished)
        {
            if (IsRunning) return;
            StartCoroutine(RunAll(species, onProgress, onFinished));
        }

        private IEnumerator RunAll(List<PlantSpecies> species, Action<string> onProgress, Action<string> onFinished)
        {
            IsRunning = true;

            // Unlimited frame rate so that the two growth modes can be compared;
            // with vsync both would be capped at the monitor refresh rate.
            int oldVSync = QualitySettings.vSyncCount;
            int oldTargetFps = Application.targetFrameRate;
            float oldSpeed = animator.SpeedMultiplier;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            animator.SpeedMultiplier = AnimationSpeed;

            // Remember the user's view settings and replace them with the fixed ones.
            int oldSeed = plant.Seed;
            int oldSides = plant.Sides;
            bool oldFlat = plant.FlatShading;
            bool oldLeaves = plant.ShowLeaves;
            bool oldSmooth = plant.SmoothGrowth;

            plant.SetSeed(BenchmarkSeed);
            plant.SetSides(BenchmarkSides);
            plant.SetFlatShading(true);
            plant.SetShowLeaves(true);

            string folder = CreateOutputFolder();
            SaveSystemInfo(folder);

            var generation = new StringBuilder();
            generation.AppendLine(Row("species", "iterations", "modules", "segments", "vertices",
                                      "generate_ms", "interpret_ms", "mesh_ms", "total_ms"));

            foreach (var s in species)
            {
                for (int n = 0; n <= s.maxIterations; n++)
                {
                    onProgress?.Invoke($"Generation: {s.displayName}, iteration {n}/{s.maxIterations}");
                    yield return null;
                    MeasureGeneration(s, n, generation);
                }
            }
            Save(folder, "generation.csv", generation);

            var frames = new StringBuilder();
            frames.AppendLine(Row("species", "mode", "frame", "growth_time", "frame_ms", "regen_ms"));

            var summary = new StringBuilder();
            summary.AppendLine(Row("species", "mode", "frames", "avg_fps", "min_fps",
                                   "avg_frame_ms", "max_frame_ms", "avg_regen_ms", "max_regen_ms"));

            double lastRegen = 0;
            bool regenerated = false;
            Action<PlantRenderer.PlantStats> listener = stats =>
            {
                lastRegen = stats.Milliseconds;
                regenerated = true;
            };
            plant.Regenerated += listener;

            foreach (var s in species)
            {
                foreach (bool smooth in new[] { false, true })
                {
                    string mode = smooth ? "smooth" : "stepped";
                    onProgress?.Invoke($"Animation: {s.displayName}, {mode}");

                    plant.SelectSpecies(s);
                    plant.SetSmoothGrowth(smooth);
                    plant.SetGrowthTime(0f);
                    yield return null;
                    yield return null;

                    regenerated = false;
                    animator.Play();

                    int frame = 0;
                    double sumFrame = 0, maxFrame = 0, sumRegen = 0, maxRegen = 0;
                    int regenCount = 0;

                    while (animator.IsPlaying)
                    {
                        yield return null;

                        double frameMs = Time.unscaledDeltaTime * 1000.0;
                        double regenMs = regenerated ? lastRegen : 0.0;
                        frames.AppendLine(Row(s.displayName, mode, frame, (double)plant.GrowthTime, frameMs, regenMs));

                        sumFrame += frameMs;
                        maxFrame = Math.Max(maxFrame, frameMs);
                        if (regenerated)
                        {
                            sumRegen += regenMs;
                            maxRegen = Math.Max(maxRegen, regenMs);
                            regenCount++;
                        }
                        regenerated = false;
                        frame++;
                    }

                    if (frame > 0)
                    {
                        double avgFrame = sumFrame / frame;
                        summary.AppendLine(Row(s.displayName, mode, frame,
                            1000.0 / avgFrame, 1000.0 / maxFrame, avgFrame, maxFrame,
                            regenCount > 0 ? sumRegen / regenCount : 0.0, maxRegen));
                    }
                }
            }

            plant.Regenerated -= listener;
            Save(folder, "animation_frames.csv", frames);
            Save(folder, "animation_summary.csv", summary);

            QualitySettings.vSyncCount = oldVSync;
            Application.targetFrameRate = oldTargetFps;
            animator.SpeedMultiplier = oldSpeed;

            plant.SetSeed(oldSeed);
            plant.SetSides(oldSides);
            plant.SetFlatShading(oldFlat);
            plant.SetShowLeaves(oldLeaves);
            plant.SetSmoothGrowth(oldSmooth);

            IsRunning = false;

            Debug.Log($"Benchmark saved to: {folder}");
            onFinished?.Invoke(folder);
        }

        /// <summary>
        /// Measures generator, turtle and mesh separately. The first run is a warm-up
        /// (JIT compilation, caches) and is not counted.
        /// </summary>
        private void MeasureGeneration(PlantSpecies s, int iterations, StringBuilder csv)
        {
            var watch = new Stopwatch();
            double generateMs = 0, interpretMs = 0, meshMs = 0;
            int moduleCount = 0, segmentCount = 0, vertexCount = 0;

            for (int run = -1; run < repetitions; run++)
            {
                watch.Restart();
                var modules = s.CreateLSystem().Generate(iterations, plant.Seed, PlantRenderer.MaxModules);
                double g = watch.Elapsed.TotalMilliseconds;

                watch.Restart();
                var interpreter = new TurtleInterpreter();
                var segments = interpreter.Interpret(modules, s.angle, s.step);
                double t = watch.Elapsed.TotalMilliseconds;

                watch.Restart();
                var builder = CreateBuilder(s);
                Mesh mesh = builder.Build(segments, null, interpreter.Leaves);
                double m = watch.Elapsed.TotalMilliseconds;

                moduleCount = modules.Count;
                segmentCount = segments.Count;
                vertexCount = mesh.vertexCount;
                Destroy(mesh);

                if (run < 0) continue;
                generateMs += g;
                interpretMs += t;
                meshMs += m;
            }

            generateMs /= repetitions;
            interpretMs /= repetitions;
            meshMs /= repetitions;

            csv.AppendLine(Row(s.displayName, iterations, moduleCount, segmentCount, vertexCount,
                               generateMs, interpretMs, meshMs, generateMs + interpretMs + meshMs));
        }

        /// <summary>Mesh builder with the same settings as the one used by the plant renderer.</summary>
        private MeshBuilder CreateBuilder(PlantSpecies s)
        {
            return new MeshBuilder
            {
                Sides = plant.Sides,
                FlatShading = plant.FlatShading,
                BaseRadius = s.baseRadius,
                Taper = s.taper,
                TrunkColor = s.trunkColor,
                TipColor = s.tipColor,
                LeafSize = s.leafSize,
                LeafWidth = s.leafWidth,
                LeafTilt = s.leafTilt,
                LeafColor = s.leafColor,
                LeafScale = plant.ShowLeaves ? 1f : 0f
            };
        }

        private static string CreateOutputFolder()
        {
            string folder = Path.Combine(Application.dataPath, "..", "Benchmarks",
                                         DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            folder = Path.GetFullPath(folder);
            Directory.CreateDirectory(folder);
            return folder;
        }

        /// <summary>Saves the hardware and settings used for the measurement.</summary>
        private void SaveSystemInfo(string folder)
        {
            var info = new StringBuilder();
            info.AppendLine($"Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            info.AppendLine($"Unity version: {Application.unityVersion}");
            info.AppendLine($"Editor: {Application.isEditor}");
            info.AppendLine($"Operating system: {SystemInfo.operatingSystem}");
            info.AppendLine($"Processor: {SystemInfo.processorType} ({SystemInfo.processorCount} threads)");
            info.AppendLine($"Memory: {SystemInfo.systemMemorySize} MB");
            info.AppendLine($"Graphics: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB, {SystemInfo.graphicsDeviceType})");
            info.AppendLine($"Resolution: {Screen.width}x{Screen.height}");
            info.AppendLine($"Quality level: {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            info.AppendLine($"Seed: {BenchmarkSeed}, sides: {BenchmarkSides}, flat shading: true, leaves: true");
            info.AppendLine($"Repetitions: {repetitions}, animation speed: x{AnimationSpeed.ToString(CultureInfo.InvariantCulture)}");
            File.WriteAllText(Path.Combine(folder, "info.txt"), info.ToString(), new UTF8Encoding(true));
        }

        private static string Row(params object[] values)
        {
            var parts = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                parts[i] = values[i] is double d
                    ? d.ToString("0.000", Numbers)
                    : Convert.ToString(values[i], Numbers);
            }
            return string.Join(Separator, parts);
        }

        private static void Save(string folder, string fileName, StringBuilder content)
        {
            // UTF-8 with BOM so that Excel reads the characters correctly.
            File.WriteAllText(Path.Combine(folder, fileName), content.ToString(), new UTF8Encoding(true));
        }
    }
}