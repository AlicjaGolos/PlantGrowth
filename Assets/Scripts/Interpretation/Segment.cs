using UnityEngine;

namespace PlantGrowth.Interpretation
{
    /// <summary>One branch segment produced by the turtle for an 'F' module.</summary>
    public readonly struct Segment
    {
        public readonly Vector3 Start;
        public readonly Vector3 End;

        /// <summary>Turtle orientation; its local Y axis points along the segment.</summary>
        public readonly Quaternion Rotation;

        /// <summary>Branching depth (0 = trunk), used for thickness and colour.</summary>
        public readonly int Depth;

        /// <summary>Growth of the segment from 0 to 1 (below 1 only while it is growing).</summary>
        public readonly float Growth;

        public Segment(Vector3 start, Vector3 end, Quaternion rotation, int depth, float growth = 1f)
        {
            Start = start;
            End = end;
            Rotation = rotation;
            Depth = depth;
            Growth = growth;
        }
    }
}
