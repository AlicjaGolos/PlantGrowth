using System.Collections.Generic;
using UnityEngine;
using PlantGrowth.Core;

namespace PlantGrowth.Interpretation
{
    public class TurtleInterpreter
    {
        public List<Segment> Interpret(List<Module> modules, float angle, float step)
        {
            var segments = new List<Segment>();
            var stack = new Stack<TurtleState>();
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
                            Vector3 end = state.Position + state.Rotation * Vector3.up * step;
                            segments.Add(new Segment(state.Position, end, state.Rotation, state.Depth));
                            state.Position = end;
                            break;
                        }
                    case 'f':
                        {
                            state.Position += state.Rotation * Vector3.up * step;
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

