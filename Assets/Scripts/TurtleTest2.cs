using UnityEngine;
using System.Collections.Generic;
using PlantGrowth.Core;
using PlantGrowth.Interpretation;

public class TurtleTest2 : MonoBehaviour
{
    [SerializeField] private float angle = 25.7f;
    [SerializeField] private float step = 0.02f;
    [SerializeField] private int iterations = 5;
    [SerializeField] private Color color = new Color32(0, 102, 0, 255);

    private List<Segment> segments;

    void Start()
    {
        var lsystem = new LSystem("A").AddRule('A', "[&FA]/////[&FA]///////[&FA]").AddRule('F', "S/////F").AddRule('S', "F");
        var modules = lsystem.Generate(iterations);
        segments = new TurtleInterpreter().Interpret(modules, angle, step);
        Debug.Log($"Segments: {segments.Count}");

    }

    void OnDrawGizmos()
    {
        if (segments == null) return; ;

        Gizmos.color = color;
        foreach (var s in segments)
        {
            Gizmos.DrawLine(transform.position + s.Start, transform.position + s.End);
        }
    }

}
