using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using PlantGrowth.Data;

public class UIController : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private PlantRenderer plant;
    [SerializeField] private List<PlantSpecies> speciesList = new List<PlantSpecies>();

    private DropdownField speciesDropdown;
    private Button customButton;
    private Button randomSeedButton;
    private VisualElement speciesParams;
    private Slider angleSlider, stepSlider, radiusSlider, taperSlider;
    private SliderInt iterationsSlider, sidesSlider;
    private IntegerField seedField;
    private Toggle flatToggle;
    private Label statsSegments, statsVertices, statsTime, statsWarning;

    void OnEnable()
    {
        var root = uiDocument.rootVisualElement;
        root.pickingMode = PickingMode.Ignore;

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
        statsSegments = root.Q<Label>("stats-segments");
        statsVertices = root.Q<Label>("stats-vertices");
        statsTime = root.Q<Label>("stats-time");
        statsWarning = root.Q<Label>("stats-warning");

        var names = new List<string>();
        foreach (var s in speciesList)
            names.Add(s.displayName);
        speciesDropdown.choices = names;
        speciesDropdown.RegisterValueChangedCallback(evt => OnSpeciesChanged());
        customButton.clicked += OnCustomClicked;

        angleSlider.RegisterValueChangedCallback(evt => EditCustom(s => s.angle = evt.newValue));
        stepSlider.RegisterValueChangedCallback(evt => EditCustom(s => s.step = evt.newValue));
        radiusSlider.RegisterValueChangedCallback(evt => EditCustom(s => s.baseRadius = evt.newValue));
        taperSlider.RegisterValueChangedCallback(evt => EditCustom(s => s.taper = evt.newValue));

        iterationsSlider.RegisterValueChangedCallback(evt => plant.SetIterations(evt.newValue));
        seedField.RegisterValueChangedCallback(evt => plant.SetSeed(evt.newValue));
        randomSeedButton.clicked += () => seedField.value = Random.Range(0, 100000);
        sidesSlider.RegisterValueChangedCallback(evt => plant.SetSides(evt.newValue));
        flatToggle.RegisterValueChangedCallback(evt => plant.SetFlatShading(evt.newValue));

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

        iterationsSlider.highValue = custom ? 8 : s.maxIterations;
        iterationsSlider.SetValueWithoutNotify(plant.Iterations);
        seedField.SetValueWithoutNotify(plant.Seed);
        sidesSlider.SetValueWithoutNotify(plant.Sides);
        flatToggle.SetValueWithoutNotify(plant.FlatShading);
    }

    private void UpdateStats(PlantRenderer.PlantStats stats)
    {
        statsSegments.text = $"Segmets: {stats.Segments}";
        statsVertices.text = $"Vertices: {stats.Vertices}";
        statsTime.text = $"Time: {stats.Milliseconds} ms";
        statsWarning.text = stats.Limited
            ? $"Plant too big: shown {stats.IterationsShown} iterations"
            : "";
    }
}