using UnityEngine;

public class GrowthAnimator : MonoBehaviour
{
    [SerializeField] private PlantRenderer plant;
    [SerializeField] private float duration = 24f;
    [SerializeField, Range(1f, 2.5f)] private float stageGrowth = 1.4f;

    public bool IsPlaying { get; private set; }
    public float SpeedMultiplier { get; set; } = 1f;

    private int MaxStage => plant.ActiveSpecies != null ? plant.ActiveSpecies.maxIterations : 0;

    public float Progress => ToProgress(plant.GrowthTime);

    public void SetProgress(float progress)
    {
        plant.SetGrowthTime(ToModelTime(Mathf.Clamp01(progress)));
    }

    public void Play()
    {
        if (Progress >= 1f)
            SetProgress(0f);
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
        if (MaxStage <= 0)
        {
            IsPlaying = false;
            return;
        }

        float p = Progress + Time.deltaTime * SpeedMultiplier / duration;
        if (p >= 1f)
        {
            p = 1f;
            IsPlaying = false;
        }
        SetProgress(p);
    }

    private float StageWeight(int stage) => Mathf.Pow(stageGrowth, stage);

    private float TotalWeight(int max)
    {
        float total = 0f;
        for (int k = 0; k < max; k++)
            total += StageWeight(k);
        return total;
    }

    private float ToModelTime(float progress)
    {
        int max = MaxStage;
        if (max <= 0) return 0f;

        float remaining = progress * TotalWeight(max);
        for (int k = 0; k < max; k++)
        {
            float w = StageWeight(k);
            if (remaining <= w)
                return k + remaining / w;
            remaining -= w;
        }
        return max;
    }

    private float ToProgress(float modelTime)
    {
        int max = MaxStage;
        if (max <= 0) return 1f;

        modelTime = Mathf.Clamp(modelTime, 0f, max);
        int stage = Mathf.Min(Mathf.FloorToInt(modelTime), max - 1);

        float done = 0f;
        for (int k = 0; k < stage; k++)
            done += StageWeight(k);
        done += (modelTime - stage) * StageWeight(stage);

        return done / TotalWeight(max);
    }
}