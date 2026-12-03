using UnityEngine;

public class GrowthAnimator : MonoBehaviour
{
    [SerializeField] private PlantRenderer plant;
    [SerializeField] private float stagesPerSecond = 0.5f;

    public bool IsPlaying { get; private set; }

    private float MaxTime => plant.ActiveSpecies != null ? plant.ActiveSpecies.maxIterations : 0f;

    public void Play()
    {
        if (plant.GrowthTime >= MaxTime)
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

        float t = plant.GrowthTime + stagesPerSecond * Time.deltaTime;
        if (t >= MaxTime)
        {
            t = MaxTime;
            IsPlaying = false;
        }
        plant.SetGrowthTime(t);
    }
}