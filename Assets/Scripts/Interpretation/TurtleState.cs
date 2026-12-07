using UnityEngine;

namespace PlantGrowth.Interpretation
{
    /// <summary>
    /// State of the turtle. It is a struct on purpose: pushing it on the stack stores a copy,
    /// so ']' restores exactly the state saved by '['.
    /// </summary>
    public struct TurtleState
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public int Depth;
    }
}
