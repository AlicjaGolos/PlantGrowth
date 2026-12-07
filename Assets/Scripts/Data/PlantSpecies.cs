using System.Collections.Generic;
using UnityEngine;
using PlantGrowth.Core;

namespace PlantGrowth.Data
{
    /// <summary>A rule as stored in a species asset and edited in the Inspector.</summary>
    [System.Serializable]
    public class RuleData
    {
        [Tooltip("Symbol to rewrite (only the first character is used).")]
        public string predecessor = "F";

        [Tooltip("Replacement string.")]
        public string successor = "F";

        [Tooltip("Relative probability when several rules share the same predecessor.")]
        [Range(0f, 1f)] public float probability = 1f;
    }

    /// <summary>
    /// A plant species stored as an asset: L-system rules plus the parameters of its
    /// geometry and leaves. New species can be added without changing any code.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSpecies", menuName = "PlantGrowth/Plant Species")]
    public class PlantSpecies : ScriptableObject
    {
        [Header("Description")]
        [Tooltip("Name shown in the species list.")]
        public string displayName = "New Species";

        [Header("L-system")]
        [Tooltip("Starting string of the L-system.")]
        public string axiom = "F";

        public List<RuleData> rules = new List<RuleData>();

        [Tooltip("Turning angle of the turtle, in degrees.")]
        public float angle = 22.5f;

        [Tooltip("Length of one F segment.")]
        public float step = 0.1f;

        [Tooltip("Number of iterations of the fully grown plant.")]
        [Range(0, 8)] public int maxIterations = 5;

        [Header("Branches")]
        [Tooltip("Radius of the trunk (depth 0).")]
        public float baseRadius = 0.03f;

        [Tooltip("Radius multiplier applied at each branching level.")]
        [Range(0.3f, 1f)] public float taper = 0.7f;

        public Color trunkColor = new Color32(92, 64, 51, 255);
        public Color tipColor = new Color32(120, 170, 70, 255);

        [Header("Leaves")]
        public Color leafColor = new Color32(90, 150, 60, 255);

        [Tooltip("Leaf length.")]
        public float leafSize = 0.05f;

        [Tooltip("Leaf width as a fraction of its length.")]
        [Range(0.1f, 1f)] public float leafWidth = 0.5f;

        [Tooltip("Angle between the leaf and its branch, in degrees.")]
        [Range(0f, 90f)] public float leafTilt = 50f;

        [Tooltip("Growth progress (0–1) at which leaves start to appear.")]
        [Range(0f, 1f)] public float leafStart = 0.6f;

        /// <summary>Builds an L-system generator from the data of this species.</summary>
        public LSystem CreateLSystem()
        {
            var lsystem = new LSystem(axiom);
            foreach (var rule in rules)
            {
                if (string.IsNullOrEmpty(rule.predecessor))
                    continue;
                lsystem.AddRule(rule.predecessor[0], rule.successor, rule.probability);
            }
            return lsystem;
        }
    }
}
