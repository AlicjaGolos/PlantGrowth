using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PlantGrowth.Interpretation;

namespace PlantGrowth.Meshing
{
    /// <summary>
    /// Builds one mesh for the whole plant: a tapered cylinder per segment and a
    /// double-sided quad per leaf. Colours are stored per vertex instead of textures.
    /// </summary>
    public class MeshBuilder
    {
        // Leaf outline: the widest point lies at this fraction of the leaf length.
        private const float LeafWidestPoint = 0.35f;

        public int Sides = 6;
        public bool FlatShading = true;
        public float BaseRadius = 0.03f;
        public float Taper = 0.7f;
        public Color TrunkColor = new Color32(92, 64, 51, 255);
        public Color TipColor = new Color32(120, 170, 70, 255);

        public float LeafSize = 0.05f;
        public float LeafWidth = 0.5f;
        public float LeafTilt = 50f;
        public float LeafScale = 1f;
        public Color LeafColor = new Color32(90, 150, 60, 255);

        // Reused between builds to avoid allocations.
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        /// <summary>
        /// Builds the plant mesh. If <paramref name="target"/> is given it is cleared and
        /// reused, otherwise a new mesh is created.
        /// </summary>
        public Mesh Build(List<Segment> segments, Mesh target = null, List<Leaf> leaves = null)
        {
            vertices.Clear();
            normals.Clear();
            colors.Clear();
            triangles.Clear();

            int maxDepth = 0;
            foreach (var segment in segments)
                maxDepth = Mathf.Max(maxDepth, segment.Depth);

            foreach (var segment in segments)
            {
                float radius = BaseRadius * Mathf.Pow(Taper, segment.Depth);
                float t = maxDepth > 0 ? (float)segment.Depth / maxDepth : 0f;
                Color color = Color.Lerp(TrunkColor, TipColor, t);

                if (FlatShading)
                    AddCylinderFlat(segment, radius, color);
                else
                    AddCylinderSmooth(segment, radius, color);
            }

            if (leaves != null && LeafScale > 0f)
            {
                foreach (var leaf in leaves)
                    AddLeaf(leaf);
            }

            var mesh = target != null ? target : new Mesh();
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Direction from the segment axis to a point on its ring.</summary>
        private static Vector3 RingDirection(Quaternion rotation, float angle)
        {
            return rotation * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        /// <summary>Cylinder with shared vertices and per-vertex normals (smooth shading).</summary>
        private void AddCylinderSmooth(Segment segment, float radius, Color color)
        {
            int start = vertices.Count;
            float step = 2f * Mathf.PI / Sides;

            for (int ring = 0; ring < 2; ring++)
            {
                Vector3 center = ring == 0 ? segment.Start : segment.End;
                for (int i = 0; i < Sides; i++)
                {
                    Vector3 direction = RingDirection(segment.Rotation, i * step);
                    vertices.Add(center + direction * radius);
                    normals.Add(direction);
                    colors.Add(color);
                }
            }

            for (int i = 0; i < Sides; i++)
            {
                int next = (i + 1) % Sides;
                int bottom0 = start + i;
                int bottom1 = start + next;
                int top0 = start + Sides + i;
                int top1 = start + Sides + next;

                AddTriangle(bottom0, top0, top1);
                AddTriangle(bottom0, top1, bottom1);
            }
        }

        /// <summary>Cylinder where every face has its own vertices and normal (low poly look).</summary>
        private void AddCylinderFlat(Segment segment, float radius, Color color)
        {
            float step = 2f * Mathf.PI / Sides;

            for (int i = 0; i < Sides; i++)
            {
                Vector3 directionA = RingDirection(segment.Rotation, i * step);
                Vector3 directionB = RingDirection(segment.Rotation, (i + 1) * step);
                Vector3 faceNormal = RingDirection(segment.Rotation, (i + 0.5f) * step);

                int v = vertices.Count;
                vertices.Add(segment.Start + directionA * radius);
                vertices.Add(segment.End + directionA * radius);
                vertices.Add(segment.End + directionB * radius);
                vertices.Add(segment.Start + directionB * radius);

                for (int k = 0; k < 4; k++)
                {
                    normals.Add(faceNormal);
                    colors.Add(color);
                }

                AddTriangle(v, v + 1, v + 2);
                AddTriangle(v, v + 2, v + 3);
            }
        }

        /// <summary>Diamond-shaped leaf tilted away from its branch, visible from both sides.</summary>
        private void AddLeaf(Leaf leaf)
        {
            float length = LeafSize * leaf.Growth * LeafScale;
            if (length <= 0f) return;
            float halfWidth = length * LeafWidth * 0.5f;

            Quaternion rotation = leaf.Rotation * Quaternion.AngleAxis(LeafTilt, Vector3.right);

            Vector3 basePoint = leaf.Position;
            Vector3 left = leaf.Position + rotation * new Vector3(-halfWidth, length * LeafWidestPoint, 0f);
            Vector3 tip = leaf.Position + rotation * new Vector3(0f, length, 0f);
            Vector3 right = leaf.Position + rotation * new Vector3(halfWidth, length * LeafWidestPoint, 0f);
            Vector3 normal = rotation * Vector3.back;

            AddLeafSide(basePoint, left, tip, right, normal, false);
            AddLeafSide(basePoint, left, tip, right, -normal, true);
        }

        /// <summary>One side of a leaf. The flipped side reverses the winding order.</summary>
        private void AddLeafSide(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, bool flip)
        {
            int v = vertices.Count;
            vertices.Add(p0);
            vertices.Add(p1);
            vertices.Add(p2);
            vertices.Add(p3);

            for (int k = 0; k < 4; k++)
            {
                normals.Add(normal);
                colors.Add(LeafColor);
            }

            if (!flip)
            {
                AddTriangle(v, v + 1, v + 2);
                AddTriangle(v, v + 2, v + 3);
            }
            else
            {
                AddTriangle(v, v + 2, v + 1);
                AddTriangle(v, v + 3, v + 2);
            }
        }

        /// <summary>Adds a triangle; vertices must be clockwise when seen from the front.</summary>
        private void AddTriangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
    }
}
