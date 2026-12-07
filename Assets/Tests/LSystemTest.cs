using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PlantGrowth.Core;

/// <summary>
/// Unit tests of the L-system generator. Expected results come from
/// Prusinkiewicz and Lindenmayer, "The Algorithmic Beauty of Plants" (ABOP).
/// </summary>
public class LSystemTests
{
    [Test]
    public void Algae_ProducesSequenceFromAbop()
    {
        var algae = new LSystem("b").AddRule('a', "ab").AddRule('b', "a");
        string[] expected = { "b", "a", "ab", "aba", "abaab", "abaababa" };

        for (int n = 0; n < expected.Length; n++)
            Assert.AreEqual(expected[n], LSystem.ToText(algae.Generate(n)), $"iteration {n}");
    }

    [Test]
    public void BracketedPlant_HasModuleCountFromAbop()
    {
        var plant = new LSystem("F").AddRule('F', "F[+F]F[-F]F");
        Assert.AreEqual(61, plant.Generate(2).Count);
    }

    [Test]
    public void BracketedPlant_SegmentCountGrowsFivefold()
    {
        var plant = new LSystem("F").AddRule('F', "F[+F]F[-F]F");
        int expected = 1;

        for (int n = 0; n <= 4; n++)
        {
            int segments = plant.Generate(n).Count(m => m.Symbol == 'F');
            Assert.AreEqual(expected, segments, $"iteration {n}");
            expected *= 5;
        }
    }

    [Test]
    public void SymbolsWithoutRules_AreCopiedUnchanged()
    {
        var system = new LSystem("+[G]-").AddRule('F', "FF");
        Assert.AreEqual("+[G]-", LSystem.ToText(system.Generate(3)));
    }

    [Test]
    public void SameSeed_GivesIdenticalPlant()
    {
        var system = CreateStochastic();
        string first = LSystem.ToText(system.Generate(4, 42));
        string second = LSystem.ToText(system.Generate(4, 42));
        Assert.AreEqual(first, second);
    }

    [Test]
    public void DifferentSeeds_GiveDifferentPlants()
    {
        var system = CreateStochastic();
        var results = new HashSet<string>();

        for (int seed = 0; seed < 10; seed++)
            results.Add(LSystem.ToText(system.Generate(4, seed)));

        Assert.Greater(results.Count, 1);
    }

    [Test]
    public void StochasticRules_FollowProbabilities()
    {
        var system = new LSystem(new string('A', 1000))
            .AddRule('A', "x", 0.75f)
            .AddRule('A', "y", 0.25f);

        int xCount = system.Generate(1, 7).Count(m => m.Symbol == 'x');

        Assert.That(xCount, Is.InRange(700, 800));
    }

    [Test]
    public void ModuleLimit_ReturnsLastCompleteIteration()
    {
        var plant = new LSystem("F").AddRule('F', "F[+F]F[-F]F");
        var result = plant.Generate(10, 0, 1000);

        Assert.LessOrEqual(result.Count, 1000);
        Assert.Less(plant.LastIterationCount, 10);
        Assert.AreEqual(LSystem.ToText(plant.Generate(plant.LastIterationCount)), LSystem.ToText(result));
    }

    [Test]
    public void Birth_FirstMatchingModuleInheritsAge()
    {
        var system = new LSystem("F").AddRule('F', "FF");
        var modules = system.Generate(1);

        Assert.AreEqual(0, modules[0].Birth, "old segment keeps its age");
        Assert.AreEqual(1, modules[1].Birth, "new segment is born in iteration 1");
    }

    private static LSystem CreateStochastic()
    {
        return new LSystem("F")
            .AddRule('F', "F[+F]F[-F]F", 0.33f)
            .AddRule('F', "F[+F]F", 0.33f)
            .AddRule('F', "F[-F]F", 0.34f);
    }
}