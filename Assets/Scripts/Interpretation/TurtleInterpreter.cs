using System.Collections.Generic;
using UnityEngine;
using PlantGrowth.Core;

namespace PlantGrowth.Interpretation
{
    public class TurtleInterpreter
    {
        private readonly List<Segment> segments = new List<Segment>();
        private readonly Stack<TurtleState> stack = new Stack<TurtleState>();
        private readonly List<Leaf> leaves = new List<Leaf>();
        public List<Leaf> Leaves => leaves;
        public List<Segment> Interpret(List<Module> modules, float angle, float step, int newestBirth = -1, float newestGrowth = 1f)
        {
            leaves.Clear();
            segments.Clear();
            stack.Clear();
            var state = new TurtleState
            {
                Position = Vector3.zero,
                Rotation = Quaternion.identity,
                Depth = 0
            };

            foreach ( var module in modules )
            {
                switch (module.Symbol)
                {
                    case 'F':
                        {
                            float growth = module.Birth == newestBirth ? newestGrowth : 1f;
                            if (growth <= 0f) break;

                            Vector3 end = state.Position + state.Rotation * Vector3.up * (step * growth);
                            segments.Add(new Segment(state.Position, end, state.Rotation, state.Depth, growth));
                            state.Position = end;
                            break;
                        }
                    case 'f':
                        {
                            float growth = module.Birth == newestBirth ? newestGrowth : 1f;
                            state.Position += state.Rotation * Vector3.up * (step * growth);
                            break;
                        }
                    case 'L':
                        {
                            float growth = module.Birth == newestBirth ? newestGrowth : 1f;
                            if (growth > 0f)
                                leaves.Add(new Leaf(state.Position, state.Rotation, growth));
                            break;
                        }

                    case '+':
                        {
                            Rotate(ref state, angle, Vector3.forward);
                            break;
                        }
                    case '-':
                        {
                            Rotate(ref state, -angle, Vector3.forward);
                            break;
                        }
                    case '&':
                        {
                            Rotate(ref state, angle, Vector3.right);
                            break;
                        }
                    case '^':
                        {
                            Rotate(ref state, -angle, Vector3.right);
                            break;
                        }
                    case '\\':
                        {
                            Rotate(ref state, angle, Vector3.up);
                            break;
                        }
                    case '/':
                        {
                            Rotate(ref state, -angle, Vector3.up);
                            break;
                        }
                    case '|':
                        {
                            Rotate(ref state, 180f, Vector3.forward);
                            break;
                        }

                    case '[':
                        {
                            stack.Push(state);
                            state.Depth++;
                            break;

                        }
                    case ']':
                        {
                            if (stack.Count > 0)
                            {
                                state = stack.Pop();
                            }
                            break;
                        }

                }
            }
            return segments;
        }

        private static void Rotate(ref TurtleState state, float degrees, Vector3 localAxis)
        {
            state.Rotation = state.Rotation * Quaternion.AngleAxis(degrees, localAxis);
        }
    }
}

