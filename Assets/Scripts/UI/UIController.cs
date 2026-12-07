using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using PlantGrowth.Data;

public class UIController : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private PlantRenderer plant;
    [SerializeField] private List<PlantSpecies> speciesList = new List<PlantSpecies>();
    [SerializeField] private GrowthAnimator animator;
    [SerializeField] private Benchmark benchmark;
    private Button benchmarkButton;
    private Label benchmarkStatus;
    private Slider timeSlider;
    private Button playButton;
    private Label phaseLabel;
    private DropdownField speciesDropdown;
    private Button customButton;
    private Button randomSeedButton;
    private VisualElement speciesParams;
    private Slider angleSlider, stepSlider, radiusSlider, taperSlider;
    private SliderInt iterationsSlider, sidesSlider;
    private IntegerField seedField;
    private Toggle flatToggle;
    private Toggle smoothToggle;
    private Label statsSegments, statsVertices, statsTime, statsWarning;
    private Toggle leavesToggle;
    private DropdownField speedDropdown;
    private static readonly float[] Speeds = { 1f, 1.5f, 2f, 3f };
    void OnEnable()
    {
        var root = uiDocument.rootVisualElement;
        root.pickingMode = PickingMode.Ignore;

        timeSlider = root.Q<Slider>("time-slider");
        playButton = root.Q<Button>("play-button");
        phaseLabel = root.Q<Label>("phase-label");
        speciesDropdown = root.Q<DropdownField>("species-dropdown");
        customButton = root.Q<Button>("custom-button");
        randomSeedButton = root.Q<Button>("random-seed-button");
        speciesParams = root.Q<VisualElement>("species-params");
        angleSlider = root.Q<Slider>("angle-slider");
        stepSlider = root.Q<Slider>("step-slider");
        radiusSlider = root.Q<Slider>("radius-slider");
        taperSlider = root.Q<Slider>("taper-slider");
        iterationsSlider = root.Q<SliderInt>("iterations-slider");
        sidesSlider = root.Q<SliderInt>("sides-slider");
        seedField = root.Q<IntegerField>("seed-field");
        flatToggle = root.Q<Toggle>("flat-toggle");
        smoothToggle = root.Q<Toggle>("smooth-toggle");
        statsSegments = root.Q<Label>("stats-segments");
        statsVertices = root.Q<Label>("stats-vertices");
        statsTime = root.Q<Label>("stats-time");
        statsWarning = root.Q<Label>("stats-warning");
        benchmarkButton = root.Q<Button>("benchmark-button");
        benchmarkStatus = root.Q<Label>("benchmark-status");
        leavesToggle = root.Q<Toggle>("leaves-toggle");
        speedDropdown = root.Q<DropdownField>("speed-dropdown");
        speedDropdown.choices = new List<string> { "x1", "x1.5", "x2", "x3" };
        speedDropdown.RegisterValueChangedCallback(evt => animator.SpeedMultiplier = Speeds[speedDropdown.index]);
        speedDropdown.index = 0;
        var names = new List<string>();
        foreach (var s in speciesList)
            names.Add(s.displayName);
        speciesDropdown.choices = names;
        speciesDropdown.RegisterValueChangedCallback(evt => OnSpeciesChanged());
        customButton.clicked += OnCustomClicked;
        benchmarkButton.clicked += OnBenchmarkClicked;

        leavesToggle.RegisterValueChangedCallback(evt => plant.SetShowLeaves(evt.newValue));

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

        timeSlider.RegisterValueChangedCallback(evt =>
        {
            animator.Pause();
            plant.SetGrowthTime(evt.newValue);
            UpdatePhaseLabel();
        });

        playButton.clicked += () => animator.Toggle();
        seedField.RegisterValueChangedCallback(evt => plant.SetSeed(evt.newValue));
        randomSeedButton.clicked += () => seedField.value = Random.Range(0, 100000);
        sidesSlider.RegisterValueChangedCallback(evt => plant.SetSides(evt.newValue));
        flatToggle.RegisterValueChangedCallback(evt => plant.SetFlatShading(evt.newValue));
        smoothToggle.RegisterValueChangedCallback(evt => plant.SetSmoothGrowth(evt.newValue));

        plant.Regenerated += UpdateStats;

        speciesDropdown.index = 0;
    }

    void OnDisable()
    {
        if (plant != null)
            plant.Regenerated -= UpdateStats;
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

    private void EditCustom(System.Action<PlantSpecies> edit)
    {
        if (!plant.IsCustom) return;
        edit(plant.ActiveSpecies);
        plant.MarkDirty();
    }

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
        leavesToggle.SetValueWithoutNotify(plant.ShowLeaves);
        iterationsSlider.highValue = 8;
        iterationsSlider.SetValueWithoutNotify(s.maxIterations);
        RefreshTimeline();
        seedField.SetValueWithoutNotify(plant.Seed);
        sidesSlider.SetValueWithoutNotify(plant.Sides);
        flatToggle.SetValueWithoutNotify(plant.FlatShading);
        smoothToggle.SetValueWithoutNotify(plant.SmoothGrowth);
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

    void Update()
    {
        if (animator.IsPlaying)
        {
            timeSlider.SetValueWithoutNotify(plant.GrowthTime);
            UpdatePhaseLabel();
        }
        playButton.text = animator.IsPlaying ? "Pause" : "Play";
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
    private void RefreshTimeline()
    {
        var s = plant.ActiveSpecies;
        if (s == null) return;
        timeSlider.highValue = s.maxIterations;
        timeSlider.SetValueWithoutNotify(plant.GrowthTime);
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

        float progress = plant.GrowthTime / s.maxIterations;
        if (progress < 0.34f) phaseLabel.text = "Seedling";
        else if (progress < 0.75f) phaseLabel.text = "Young plant";
        else phaseLabel.text = "Mature";
    }
}