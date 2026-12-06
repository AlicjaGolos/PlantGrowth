using System.Collections.Generic;
using UnityEngine;
using PlantGrowth.Core;

namespace PlantGrowth.Data
{
    [System.Serializable]
    public class RuleData
    {
        public string predecessor = "F";
        public string successor = "F";
        [Range(0f, 1f)] public float probability = 1f;
    }

    [CreateAssetMenu(fileName = "NewSpecies", menuName = "PlantGrowth/Plant Species")]
    public class PlantSpecies : ScriptableObject
    {
        [Header("Description")]
        public string displayName = "New Species";

        [Header("L-system")]
        public string axiom = "F";
        public List<RuleData> rules = new List<RuleData>();
        public float angle = 22.5f;
        public float step = 0.1f;
        [Range(0, 8)] public int maxIterations = 5;

        [Header("Branches")]
        public float baseRadius = 0.03f;
        [Range(0.3f, 1f)] public float taper = 0.7f;
        public Color trunkColor = new Color32(92, 64, 51, 255);
        public Color tipColor = new Color32(120, 170, 70, 255);
        [Header("Leaves")]
        public Color leafColor = new Color32(90, 150, 60, 255);
        public float leafSize = 0.05f;
        [Range(0.1f, 1f)] public float leafWidth = 0.5f;
        [Range(0f, 90f)] public float leafTilt = 50f;
        [Range(0f, 1f)] public float leafStart = 0.6f;
        public LSystem CreateLSystem()
        {
            var lsystem = new LSystem(axiom);
            foreach (var rule in rules)
            {
                if (string.IsNullOrEmpty(rule.predecessor)) continue;
                lsystem.AddRule(rule.predecessor[0], rule.successor, rule.probability);
            }
            return lsystem;
        }
    }
}