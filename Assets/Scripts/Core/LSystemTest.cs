using UnityEngine;
using PlantGrowth.Core;
public class LSystemTest : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        var algae = new LSystem("b").AddRule('a', "ab").AddRule('b', "a");
        for (int n = 0; n <=5; n++)
        {
            Debug.Log($"Algae n={n}:{LSystem.ToText(algae.Generate(n))}");
        }


        var plant = new LSystem("F").AddRule('F', "F[+F]F[-F]F");
        var result = plant.Generate(2);
        Debug.Log($"Plant n=2:{result.Count}modules\n{LSystem.ToText(result)}");

        var stochastic = new LSystem("F").AddRule('F', "F[+F]F[-F]F", 0.33f).AddRule('F', "F[+F]F", 0.33f).AddRule('F', "F[-F]F", 0.34f);

        Debug.Log($"Seed 42: {LSystem.ToText(stochastic.Generate(2,42))}");
        Debug.Log($"Seed 42: {LSystem.ToText(stochastic.Generate(2, 42))}");
        Debug.Log($"Seed 7: {LSystem.ToText(stochastic.Generate(2, 7))}");
        Debug.Log($"Seed 0: {LSystem.ToText(stochastic.Generate(2, 0))}");


    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
