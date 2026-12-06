using UnityEngine;

namespace PlantGrowth.Interpretation
{
    public readonly struct Leaf
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly float Growth;

        public Leaf(Vector3 position, Quaternion rotation, float growth)
        {
            Position = position;
            Rotation = rotation;
            Growth = growth;
        }
    }
}