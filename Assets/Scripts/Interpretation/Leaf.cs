using UnityEngine;

namespace PlantGrowth.Interpretation
{
    /// <summary>A leaf placed by the turtle for an 'L' module.</summary>
    public readonly struct Leaf
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        /// <summary>Growth of the leaf from 0 to 1.</summary>
        public readonly float Growth;

        public Leaf(Vector3 position, Quaternion rotation, float growth)
        {
            Position = position;
            Rotation = rotation;
            Growth = growth;
        }
    }
}
