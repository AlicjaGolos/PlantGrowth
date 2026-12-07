using System.Collections.Generic;
using UnityEngine;
using PlantGrowth.Core;

namespace PlantGrowth.Interpretation
{
    /// <summary>
    /// 3D turtle interpretation of an L-system string. Converts modules into branch segments
    /// and leaves. The turtle moves along its local Y axis.
    /// </summary>
    /// <remarks>
    /// Symbols: F move and draw, f move without drawing, L leaf,
    /// + / - turn around Z, &amp; / ^ pitch around X, \ / / roll around Y, | turn back,
    /// [ / ] push / pop the state. Other symbols are ignored.
    /// The returned lists are reused between calls to avoid allocations.
    /// </remarks>
    public class TurtleInterpreter
    {
        private readonly List<Segment> segments = new List<Segment>();
        private readonly List<Leaf> leaves = new List<Leaf>();
        private readonly Stack<TurtleState> stack = new Stack<TurtleState>();

        /// <summary>Leaves produced by the last <see cref="Interpret"/> call.</summary>
        public List<Leaf> Leaves => leaves;

        /// <summary>
        /// Interprets the modules and returns the segments.
        /// Modules born in iteration <paramref name="newestBirth"/> are scaled by
        /// <paramref name="newestGrowth"/> to animate smooth growth.
        /// </summary>
        public List<Segment> Interpret(List<Module> modules, float angle, float step,
                                       int newestBirth = -1, float newestGrowth = 1f)
        {
            segments.Clear();
            leaves.Clear();
            stack.Clear();

            var state = new TurtleState
            {
                Position = Vector3.zero,
                Rotation = Quaternion.identity,
                Depth = 0
            };

            foreach (var module in modules)
            {
                float growth = module.Birth == newestBirth ? newestGrowth : 1f;

                switch (module.Symbol)
                {
                    case 'F':
                    {
                        if (growth <= 0f) break;
                        Vector3 end = state.Position + state.Rotation * Vector3.up * (step * growth);
                        segments.Add(new Segment(state.Position, end, state.Rotation, state.Depth, growth));
                        state.Position = end;
                        break;
                    }
                    case 'f':
                        state.Position += state.Rotation * Vector3.up * (step * growth);
                        break;

                    case 'L':
                        if (growth > 0f)
                            leaves.Add(new Leaf(state.Position, state.Rotation, growth));
                        break;

                    // Bending angles grow with the new branch, so it opens out gradually.
                    case '+': Rotate(ref state, angle * growth, Vector3.forward); break;
                    case '-': Rotate(ref state, -angle * growth, Vector3.forward); break;
                    case '&': Rotate(ref state, angle * growth, Vector3.right); break;
                    case '^': Rotate(ref state, -angle * growth, Vector3.right); break;
                    case '|': Rotate(ref state, 180f * growth, Vector3.forward); break;

                    // Roll sets where a bud sits around the stem; it applies immediately.
                    case '\\': Rotate(ref state, angle, Vector3.up); break;
                    case '/': Rotate(ref state, -angle, Vector3.up); break;

                    case '[':
                        stack.Push(state);
                        state.Depth++;
                        break;

                    case ']':
                        if (stack.Count > 0)
                            state = stack.Pop();
                        break;
                }
            }
            return segments;
        }

        /// <summary>Rotates the turtle around one of its own (local) axes.</summary>
        private static void Rotate(ref TurtleState state, float degrees, Vector3 localAxis)
        {
            state.Rotation = state.Rotation * Quaternion.AngleAxis(degrees, localAxis);
        }
    }
}
