using System.Collections.Generic;

namespace PlantGrowth.Core
{
    /// <summary>
    /// A production rule: predecessor → successor, chosen with the given probability.
    /// Several rules with the same predecessor form a stochastic L-system.
    /// </summary>
    public class Rule
    {
        public char Predecessor { get; }
        public List<Module> Successor { get; }
        public float Probability { get; }

        public Rule(char predecessor, string successor, float probability = 1f)
        {
            Predecessor = predecessor;
            Successor = LSystem.Parse(successor);
            Probability = probability;
        }
    }
}
