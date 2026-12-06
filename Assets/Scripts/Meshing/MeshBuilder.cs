using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using PlantGrowth.Interpretation;

namespace PlantGrowth.Meshing
{
    public class MeshBuilder
    {
        public int Sides = 6;
        public float BaseRadius = 0.03f;
        public float Taper = 0.7f;
        public bool FlatShading = true;
        public Color TrunkColor = new Color32(92, 64, 51, 255);
        public Color TipColor = new Color32(120, 170, 70, 255);

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        public Mesh Build(List<Segment> segments, Mesh target = null)
        {
            vertices.Clear(); 
            normals.Clear(); 
            colors.Clear();
            triangles.Clear();

            int maxDepth = 0;

            foreach (var segment  in segments)
            {
                maxDepth = Mathf.Max(maxDepth, segment.Depth);
            }
            foreach (var segment in segments)
            {
                float radius = BaseRadius * Mathf.Pow(Taper, segment.Depth) * segment.Growth;
                float t = maxDepth > 0 ? (float)segment.Depth / maxDepth : 0f;
                Color color = Color.Lerp(TrunkColor, TipColor, t);

                if (FlatShading)
                {
                    AddCylinderFlat(segment, radius, color);

                }
                else
                {
                    AddCylinderSmooth(segment, radius, color);
                }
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

        private static Vector3 RingDirection(Quaternion rotation, float angle)
        {
            return rotation * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        }

        private void AddCylinderSmooth(Segment segment, float radius, Color color)
        {
            int start = vertices.Count;
            float step = 2f * Mathf.PI / Sides;

            for (int ring = 0; ring <2; ring++)
            {
                Vector3 center = ring == 0 ? segment.Start : segment.End;
                for (int i = 0; i < Sides; i++)
                {
                    Vector3 dir = RingDirection(segment.Rotation, i * step);
                    vertices.Add(center + dir * radius);
                    normals.Add(dir);
                    colors.Add(color);
                }
            }

            for (int i = 0; i < Sides; i++)
            {
                int next = (i + 1) % Sides;
                int b0 = start + i;
                int b1 = start + next;
                int t0 = start + Sides + i;
                int t1 = start + Sides + next;
            
                triangles.Add(b0);
                triangles.Add(t0);
                triangles.Add(t1);
                triangles.Add(b0);
                triangles.Add(t1);
                triangles.Add(b1);

            }
        }

        private void AddCylinderFlat(Segment segment, float radius, Color color)
        {
            float step = 2f * Mathf.PI / Sides;

            for (int i = 0; i < Sides; i++)
            {
                Vector3 dirA = RingDirection(segment.Rotation, i * step);
                Vector3 dirB = RingDirection(segment.Rotation, (i + 1) * step);
                Vector3 faceNormal = RingDirection(segment.Rotation, (i + 0.5f) * step);

                int v = vertices.Count;
                vertices.Add(segment.Start + dirA * radius);
                vertices.Add(segment.End + dirA * radius);
                vertices.Add(segment.End + dirB * radius);
                vertices.Add(segment.Start + dirB * radius);
                
                for(int k = 0; k < 4; k++)
                {
                    normals.Add(faceNormal);
                    colors.Add(color);
                }

                triangles.Add(v);
                triangles.Add(v+1);
                triangles.Add(v+2);
                triangles.Add(v);
                triangles.Add(v+2);
                triangles.Add(v+3);
            }
        }
    }
}

