using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using PlantGrowth.Data;
using PlantGrowth.Diagnostics;
using PlantGrowth.Rendering;
using Random = UnityEngine.Random;
using UnityEngine.InputSystem;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Connects the UI Toolkit interface (MainUI.uxml) with the plant, the growth animator
    /// and the benchmark. Element names must match the "name" attributes in the UXML file.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        private const int MaxCustomIterations = 8;
        private const int MaxRandomSeed = 100000;
        private const float SeedlingPhaseEnd = 0.34f;
        private const float YoungPhaseEnd = 0.75f;

        private static readonly float[] Speeds = { 1f, 1.5f, 2f, 3f };
        private static readonly string[] SpeedLabels = { "x1", "x1.5", "x2", "x3" };

        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private PlantRenderer plant;
        [SerializeField] private GrowthAnimator animator;
        [SerializeField] private Benchmark benchmark;

        [SerializeField, Tooltip("Preset species in the order shown in the list.")]
        private List<PlantSpecies> speciesList = new List<PlantSpecies>();

        // Top bar
        private DropdownField speciesDropdown;
        private Button customButton;

        // Plant parameters (editable only in custom mode)
        private VisualElement speciesParams;
        private Slider angleSlider, stepSlider, radiusSlider, taperSlider;
        private SliderInt iterationsSlider;

        // Growth
        private IntegerField seedField;
        private Button randomSeedButton;
        private Toggle smoothToggle;

        // View
        private SliderInt sidesSlider;
        private Toggle flatToggle;
        private Toggle leavesToggle;

        // Statistics
        private Label statsSegments, statsVertices, statsTime, statsWarning;
        private Button benchmarkButton;
        private Label benchmarkStatus;

        // Timeline
        private Button playButton;
        private Button speedButton;
        private Slider timeSlider;
        private Label phaseLabel;
        private int speedIndex = 0;

        void OnEnable()
        {
            var root = uiDocument.rootVisualElement;

            // The full-screen container must not catch the mouse, otherwise the camera
            // would always think the pointer is over the interface.
            root.pickingMode = PickingMode.Ignore;

            FindElements(root);
            RegisterCallbacks();

            // Number fields inside sliders exist only after the UI has been built.
            root.schedule.Execute(FormatSliderValues);

            plant.Regenerated += UpdateStats;

            ApplySpeed();
            speciesDropdown.index = 0;
        }

        void OnDisable()
        {
            if (plant != null)
                plant.Regenerated -= UpdateStats;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Application.Quit();
            if (animator.IsPlaying)
            {
                timeSlider.SetValueWithoutNotify(animator.Progress);
                UpdatePhaseLabel();
            }
            playButton.text = animator.IsPlaying ? "Pause" : "Play";
        }

        private void FindElements(VisualElement root)
        {
            speciesDropdown = root.Q<DropdownField>("species-dropdown");
            customButton = root.Q<Button>("custom-button");

            speciesParams = root.Q<VisualElement>("species-params");
            angleSlider = root.Q<Slider>("angle-slider");
            stepSlider = root.Q<Slider>("step-slider");
            radiusSlider = root.Q<Slider>("radius-slider");
            taperSlider = root.Q<Slider>("taper-slider");
            iterationsSlider = root.Q<SliderInt>("iterations-slider");

            seedField = root.Q<IntegerField>("seed-field");
            randomSeedButton = root.Q<Button>("random-seed-button");
            smoothToggle = root.Q<Toggle>("smooth-toggle");

            sidesSlider = root.Q<SliderInt>("sides-slider");
            flatToggle = root.Q<Toggle>("flat-toggle");
            leavesToggle = root.Q<Toggle>("leaves-toggle");

            statsSegments = root.Q<Label>("stats-segments");
            statsVertices = root.Q<Label>("stats-vertices");
            statsTime = root.Q<Label>("stats-time");
            statsWarning = root.Q<Label>("stats-warning");
            benchmarkButton = root.Q<Button>("benchmark-button");
            benchmarkStatus = root.Q<Label>("benchmark-status");

            playButton = root.Q<Button>("play-button");
            speedButton = root.Q<Button>("speed-button");
            timeSlider = root.Q<Slider>("time-slider");
            phaseLabel = root.Q<Label>("phase-label");
        }

        private void RegisterCallbacks()
        {
            // Species
            var names = new List<string>();
            foreach (var s in speciesList)
                names.Add(s.displayName);
            speciesDropdown.choices = names;
            speciesDropdown.RegisterValueChangedCallback(evt => OnSpeciesChanged());
            customButton.clicked += OnCustomClicked;

            // Plant parameters
            angleSlider.RegisterValueChangedCallback(evt => EditCustom(s => s.angle = evt.newValue));
            stepSlider.RegisterValueChangedCallback(evt => EditCustom(s => s.step = evt.newValue));
            radiusSlider.RegisterValueChangedCallback(evt => EditCustom(s => s.baseRadius = evt.newValue));
            taperSlider.RegisterValueChangedCallback(evt => EditCustom(s => s.taper = evt.newValue));
            iterationsSlider.RegisterValueChangedCallback(evt =>
            {
                EditCustom(s => s.maxIterations = evt.newValue);
                plant.SetGrowthTime(evt.newValue);
                RefreshTimeline();
            });

            // Growth
            seedField.RegisterValueChangedCallback(evt => plant.SetSeed(evt.newValue));
            randomSeedButton.clicked += () => seedField.value = Random.Range(0, MaxRandomSeed);
            smoothToggle.RegisterValueChangedCallback(evt => plant.SetSmoothGrowth(evt.newValue));

            // View
            sidesSlider.RegisterValueChangedCallback(evt => plant.SetSides(evt.newValue));
            flatToggle.RegisterValueChangedCallback(evt => plant.SetFlatShading(evt.newValue));
            leavesToggle.RegisterValueChangedCallback(evt => plant.SetShowLeaves(evt.newValue));

            // Statistics
            benchmarkButton.clicked += OnBenchmarkClicked;

            // Timeline
            playButton.clicked += () => animator.Toggle();
            speedButton.clicked += CycleSpeed;
            timeSlider.RegisterValueChangedCallback(evt =>
            {
                animator.Pause();
                animator.SetProgress(evt.newValue);
                UpdatePhaseLabel();
            });
        }

        private void FormatSliderValues()
        {
            SetFormat(angleSlider, "0.0");
            SetFormat(stepSlider, "0.000");
            SetFormat(radiusSlider, "0.000");
            SetFormat(taperSlider, "0.00");
        }

        private static void SetFormat(Slider slider, string format)
        {
            var field = slider.Q<FloatField>();
            if (field != null)
                field.formatString = format;
        }

        private void OnSpeciesChanged()
        {
            int i = speciesDropdown.index;
            if (i < 0 || i >= speciesList.Count) return;

            animator.Pause();
            plant.SelectSpecies(speciesList[i]);
            RefreshControls();
        }

        private void OnCustomClicked()
        {
            plant.StartCustom();
            RefreshControls();
        }

        /// <summary>Applies an edit to the active species, but only in custom mode.</summary>
        private void EditCustom(Action<PlantSpecies> edit)
        {
            if (!plant.IsCustom) return;
            edit(plant.ActiveSpecies);
            plant.MarkDirty();
        }

        /// <summary>
        /// Updates all controls to the current plant. SetValueWithoutNotify moves a control
        /// without triggering its callback, which would otherwise cause another rebuild.
        /// </summary>
        private void RefreshControls()
        {
            var s = plant.ActiveSpecies;
            if (s == null) return;
            bool custom = plant.IsCustom;

            speciesParams.SetEnabled(custom);
            customButton.text = custom ? "Start again" : "Custom plant";

            angleSlider.SetValueWithoutNotify(s.angle);
            stepSlider.SetValueWithoutNotify(s.step);
            radiusSlider.SetValueWithoutNotify(s.baseRadius);
            taperSlider.SetValueWithoutNotify(s.taper);
            iterationsSlider.highValue = MaxCustomIterations;
            iterationsSlider.SetValueWithoutNotify(s.maxIterations);

            seedField.SetValueWithoutNotify(plant.Seed);
            smoothToggle.SetValueWithoutNotify(plant.SmoothGrowth);

            sidesSlider.SetValueWithoutNotify(plant.Sides);
            flatToggle.SetValueWithoutNotify(plant.FlatShading);
            leavesToggle.SetValueWithoutNotify(plant.ShowLeaves);

            RefreshTimeline();
        }

        private void UpdateStats(PlantRenderer.PlantStats stats)
        {
            statsSegments.text = $"Segments: {stats.Segments}";
            statsVertices.text = $"Vertices: {stats.Vertices}";
            statsTime.text = $"Time: {stats.Milliseconds:0.0} ms";
            statsWarning.text = stats.Limited
                ? $"Plant too big: shown {stats.IterationsShown} iterations"
                : "";
        }

        private void OnBenchmarkClicked()
        {
            animator.Pause();
            SetControlsEnabled(false);

            benchmark.Run(speciesList,
                message => benchmarkStatus.text = message,
                folder =>
                {
                    SetControlsEnabled(true);
                    OnSpeciesChanged();
                    benchmarkStatus.text = $"Saved to: {folder}";
                });
        }

        private void SetControlsEnabled(bool enabled)
        {
            var root = uiDocument.rootVisualElement;
            root.Q("top-bar").SetEnabled(enabled);
            root.Q("left-panel").SetEnabled(enabled);
            root.Q("bottom-bar").SetEnabled(enabled);
            benchmarkButton.SetEnabled(enabled);
        }

        private void CycleSpeed()
        {
            speedIndex = (speedIndex + 1) % Speeds.Length;
            ApplySpeed();
        }

        private void ApplySpeed()
        {
            animator.SpeedMultiplier = Speeds[speedIndex];
            speedButton.text = SpeedLabels[speedIndex];
        }

        private void RefreshTimeline()
        {
            if (plant.ActiveSpecies == null) return;
            timeSlider.highValue = 1f;
            timeSlider.SetValueWithoutNotify(animator.Progress);
            UpdatePhaseLabel();
        }

        private void UpdatePhaseLabel()
        {
            var s = plant.ActiveSpecies;
            if (s == null || s.maxIterations == 0)
            {
                phaseLabel.text = "-";
                return;
            }

            float progress = animator.Progress;
            if (progress < SeedlingPhaseEnd) phaseLabel.text = "Seedling";
            else if (progress < YoungPhaseEnd) phaseLabel.text = "Young plant";
            else phaseLabel.text = "Mature";
        }
    }
}
