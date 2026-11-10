using System.Collections.Generic;

namespace PlantGrowth.Core
{
    public class Rule
    {
        public char Predecessor { get; }
        public List<Module> Successor { get; }
        public float Probability { get; }

        public Rule(char predecessor, string successor, float probability)
        {
            Predecessor = predecessor;
            Successor = LSystem.Parse(successor);
            Probability = probability;
        }
    }
}