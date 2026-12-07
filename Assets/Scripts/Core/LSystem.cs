using System;
using System.Collections.Generic;
using System.Text;

namespace PlantGrowth.Core
{
    /// <summary>
    /// L-system generator: an axiom and a set of (optionally stochastic) rules applied
    /// in parallel to every module. Pure C#, independent of Unity.
    /// </summary>
    public class LSystem
    {
        private readonly List<Module> axiom;
        private readonly Dictionary<char, List<Rule>> rules = new Dictionary<char, List<Rule>>();

        public LSystem(string axiom)
        {
            this.axiom = Parse(axiom);
        }

        /// <summary>Number of iterations actually performed by the last <see cref="Generate"/> call.</summary>
        public int LastIterationCount { get; private set; }

        /// <summary>Adds a rule. Returns this instance so that calls can be chained.</summary>
        public LSystem AddRule(char predecessor, string successor, float probability = 1f)
        {
            if (!rules.TryGetValue(predecessor, out var list))
            {
                list = new List<Rule>();
                rules[predecessor] = list;
            }
            list.Add(new Rule(predecessor, successor, probability));
            return this;
        }

        /// <summary>
        /// Rewrites the axiom <paramref name="iterations"/> times. All modules are rewritten
        /// in parallel: the next state is built in a new list while the current one is only read.
        /// </summary>
        /// <param name="iterations">Number of rewriting steps.</param>
        /// <param name="seed">Random seed; the same seed always produces the same result.</param>
        /// <param name="maxModules">
        /// Safety limit. If an iteration would exceed it, generation stops and the result
        /// of the last complete iteration is returned (see <see cref="LastIterationCount"/>).
        /// </param>
        public List<Module> Generate(int iterations, int seed = 0, int maxModules = int.MaxValue)
        {
            var random = new Random(seed);
            var current = new List<Module>(axiom);
            LastIterationCount = 0;

            for (int i = 0; i < iterations; i++)
            {
                var next = new List<Module>(current.Count * 2);
                int birth = i + 1;

                foreach (var module in current)
                {
                    if (rules.TryGetValue(module.Symbol, out var candidates))
                        AppendSuccessor(next, module, Choose(candidates, random).Successor, birth);
                    else
                        next.Add(module);

                    if (next.Count > maxModules)
                        break;
                }

                if (next.Count > maxModules)
                    break;

                current = next;
                LastIterationCount = birth;
            }
            return current;
        }

        /// <summary>Converts text such as "F[+F]F" into a list of modules.</summary>
        public static List<Module> Parse(string text)
        {
            var result = new List<Module>(text.Length);
            foreach (char c in text)
            {
                if (!char.IsWhiteSpace(c))
                    result.Add(new Module(c));
            }
            return result;
        }

        /// <summary>Converts a list of modules back to text (for debugging and tests).</summary>
        public static string ToText(List<Module> modules)
        {
            var builder = new StringBuilder(modules.Count);
            foreach (var module in modules)
                builder.Append(module.ToString());
            return builder.ToString();
        }

        /// <summary>
        /// Appends a successor to the next state. The first module with the same symbol as the
        /// predecessor is treated as the same organ and keeps its age; all others are new.
        /// </summary>
        private static void AppendSuccessor(List<Module> next, Module predecessor, List<Module> successor, int birth)
        {
            bool inherited = false;
            foreach (var module in successor)
            {
                if (!inherited && module.Symbol == predecessor.Symbol)
                {
                    next.Add(module.WithBirth(predecessor.Birth));
                    inherited = true;
                }
                else
                {
                    next.Add(module.WithBirth(birth));
                }
            }
        }

        /// <summary>Picks one rule at random, weighted by the rule probabilities.</summary>
        private static Rule Choose(List<Rule> candidates, Random random)
        {
            if (candidates.Count == 1)
                return candidates[0];

            float total = 0f;
            foreach (var rule in candidates)
                total += rule.Probability;

            float roll = (float)random.NextDouble() * total;
            foreach (var rule in candidates)
            {
                roll -= rule.Probability;
                if (roll <= 0f)
                    return rule;
            }

            // Guards against floating-point rounding leaving a tiny positive remainder.
            return candidates[candidates.Count - 1];
        }
    }
}
