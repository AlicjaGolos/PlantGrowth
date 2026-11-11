using UnityEngine;

namespace PlantGrowth.Interpretation
{
    public readonly struct Segment
    {
        public readonly Vector3 Start;
        public readonly Vector3 End;
        public readonly int Depth;

        public Segment(Vector3 start, Vector3 end, int depth)
        {
            Start = start;
            End = end;
            Depth = depth;
        }
    }
}