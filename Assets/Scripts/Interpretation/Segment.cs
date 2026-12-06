using UnityEngine;

namespace PlantGrowth.Interpretation
{
    public readonly struct Segment
    {
        public readonly Vector3 Start;
        public readonly Vector3 End;
        public readonly Quaternion Rotation;
        public readonly int Depth;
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