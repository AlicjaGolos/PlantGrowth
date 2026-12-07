using UnityEngine;

public class GrowthAnimator : MonoBehaviour
{
    [SerializeField] private PlantRenderer plant;
    [SerializeField] private float duration = 12f;
    [SerializeField, Range(1f, 2.5f)] private float stageGrowth = 1.4f;
    public float SpeedMultiplier { get; set; } = 1f;
    public bool IsPlaying { get; private set; }

    private int MaxStage => plant.ActiveSpecies != null ? plant.ActiveSpecies.maxIterations : 0;

    public void Play()
    {
        if (plant.GrowthTime >= MaxStage)
            plant.SetGrowthTime(0f);
        IsPlaying = true;
    }

    public void Pause()
    {
        IsPlaying = false;
    }

    public void Toggle()
    {
        if (IsPlaying) Pause();
        else Play();
    }

    void Update()
    {
        if (!IsPlaying) return;

        int max = MaxStage;
        if (max <= 0)
        {
            IsPlaying = false;
            return;
        }

        float t = plant.GrowthTime;
        int stage = Mathf.Min(Mathf.FloorToInt(t), max - 1);
        t += Time.deltaTime * SpeedMultiplier / StageDuration(stage, max);

        if (t >= max)
        {
            t = max;
            IsPlaying = false;
        }
        plant.SetGrowthTime(t);
    }

    private float StageDuration(int stage, int max)
    {
        float total = 0f;
        for (int k = 0; k < max; k++)
            total += Mathf.Pow(stageGrowth, k);

        return duration * Mathf.Pow(stageGrowth, stage) / total;
    }
}