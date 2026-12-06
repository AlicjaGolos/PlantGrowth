using System;
using System.Collections.Generic;
using System.Text;

namespace PlantGrowth.Core
{
    public class LSystem
    {
        private readonly List<Module> axiom;
        private readonly Dictionary<char, List<Rule>> rules = new Dictionary<char, List<Rule>>();

        public int LastIterationCount { get; private set; }
        public LSystem(string axiom)
        {
            this.axiom = Parse(axiom);
        }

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

        public List<Module> Generate(int iterations, int seed = 0, int maxModules = int.MaxValue)
        {
            var random = new Random(seed);
            var current = new List<Module>(axiom);
            LastIterationCount = 0;

            for (int i = 0; i < iterations; i++)
            {
                var next = new List<Module>(current.Count * 2);
                foreach (var module in current)
                {
                    if (rules.TryGetValue(module.Symbol, out var candidates))
                    {
                        var successor = Choose(candidates, random).Successor;
                        bool inherited = false;
                        foreach (var m in successor)
                        {
                            if (!inherited && m.Symbol == module.Symbol)
                            {
                                next.Add(m.WithBirth(module.Birth));
                                inherited = true;
                            }
                            else
                            {
                                next.Add(m.WithBirth(i + 1));
                            }
                        }
                    }
                    else
                    {
                        next.Add(module);
                    }

                    if (next.Count > maxModules) break;
                }

                if (next.Count > maxModules) break;

                current = next;
                LastIterationCount = i + 1;
            }
            return current;
        }

        private static Rule Choose(List<Rule> candidates, Random random)
        {
            if (candidates.Count == 1)
            {
                return candidates[0];
            }

            float total = 0f;
            foreach (var r in candidates)
            {
                total += r.Probability;
            }

            float roll = (float)random.NextDouble() * total;

            foreach (var r in candidates)
            {
                roll -= r.Probability;
                if (roll <= 0f)
                {
                    return r;
                }
            }
            return candidates[candidates.Count - 1];

        }

        public static List<Module> Parse(string text)
        {
            var result = new List<Module>(text.Length);
            foreach(char c in text)
            {
                if (!char.IsWhiteSpace(c))
                {
                    result.Add(new Module(c));
                }
            }
            return result;
        }

        public static string ToText(List<Module> modules)
        {
            var sb = new StringBuilder(modules.Count);
            foreach(var m  in modules)
            {
                sb.Append(m.ToString());
            }
            return sb.ToString();

        }
    }
}