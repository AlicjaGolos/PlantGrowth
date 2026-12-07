using UnityEngine;

namespace PlantGrowth.Rendering
{
    /// <summary>
    /// Plays the growth animation. Separates two times:
    /// model time (L-system iterations, see <see cref="PlantRenderer.GrowthTime"/>) and
    /// visual progress (0–1, shown on the timeline). Later stages add much more of the plant,
    /// so they get proportionally more of the animation time.
    /// </summary>
    public class GrowthAnimator : MonoBehaviour
    {
        [SerializeField] private PlantRenderer plant;

        [SerializeField, Tooltip("Duration of the whole animation at x1 speed, in seconds.")]
        private float duration = 24f;

        [SerializeField, Range(1f, 2.5f),
         Tooltip("How many times longer each stage is than the previous one. 1 = equal stages.")]
        private float stageGrowth = 1.4f;

        public bool IsPlaying { get; private set; }

        /// <summary>Playback speed multiplier (x1, x1.5, …).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Visual progress of the growth (0–1), derived from the plant's model time.</summary>
        public float Progress => ToProgress(plant.GrowthTime);

        private int MaxStage => plant.ActiveSpecies != null ? plant.ActiveSpecies.maxIterations : 0;

        void Update()
        {
            if (!IsPlaying) return;

            if (MaxStage <= 0)
            {
                IsPlaying = false;
                return;
            }

            float progress = Progress + Time.deltaTime * SpeedMultiplier / duration;
            if (progress >= 1f)
            {
                progress = 1f;
                IsPlaying = false;
            }
            SetProgress(progress);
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

        /// <summary>Moves the plant to the given visual progress (0–1).</summary>
        public void SetProgress(float progress)
        {
            plant.SetGrowthTime(ToModelTime(Mathf.Clamp01(progress)));
        }

        /// <summary>Share of the animation given to a stage: stageGrowth^stage.</summary>
        private float StageWeight(int stage) => Mathf.Pow(stageGrowth, stage);

        private float TotalWeight(int stages)
        {
            float total = 0f;
            for (int k = 0; k < stages; k++)
                total += StageWeight(k);
            return total;
        }

        /// <summary>Visual progress (0–1) → model time (0–max iterations).</summary>
        private float ToModelTime(float progress)
        {
            int max = MaxStage;
            if (max <= 0) return 0f;

            float remaining = progress * TotalWeight(max);
            for (int k = 0; k < max; k++)
            {
                float weight = StageWeight(k);
                if (remaining <= weight)
                    return k + remaining / weight;
                remaining -= weight;
            }
            return max;
        }

        /// <summary>Model time (0–max iterations) → visual progress (0–1).</summary>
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
}
