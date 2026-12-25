using System.Collections.Generic;
using UnityEngine;

namespace RndSlimeMod.Content
{

    internal sealed class SurfaceMesh
    {
        public Vector3[] Vertices;
        public Vector3[] Normals;
        public int[] Triangles;
        public BoneWeight[] Weights;
        public Color[] Colors;
        public Vector2[] Uv;
        public Vector2[] Uv2;
        public Vector4[] Tangents;

        public static SurfaceMesh FromMesh(Mesh mesh, bool withWeights, bool withColors = false)
        {
            if (mesh == null || !mesh.isReadable)
                return null;

            SurfaceMesh s = new SurfaceMesh();
            s.Vertices = mesh.vertices;
            s.Triangles = mesh.triangles;
            s.Normals = mesh.normals;

            if (s.Normals == null || s.Normals.Length != s.Vertices.Length)
                s.Normals = ComputeNormals(s.Vertices, s.Triangles);

            if (withColors)
            {
                int n = s.Vertices.Length;
                Color[] colors = mesh.colors;
                if (colors != null && colors.Length == n)
                    s.Colors = colors;

                Vector2[] uv = mesh.uv;
                if (uv != null && uv.Length == n)
                    s.Uv = uv;

                var uv2 = new List<Vector2>();
                mesh.GetUVs(1, uv2);
                if (uv2.Count == n)
                    s.Uv2 = uv2.ToArray();

                Vector4[] tangents = mesh.tangents;
                if (tangents != null && tangents.Length == n)
                    s.Tangents = tangents;
            }

            if (withWeights)
            {
                s.Weights = mesh.boneWeights;
                if (s.Weights == null || s.Weights.Length != s.Vertices.Length)
                    return null;
            }
            return s.Vertices.Length > 0 && s.Triangles.Length > 0 ? s : null;
        }

        public static SurfaceMesh FromLists(List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
        {
            SurfaceMesh s = new SurfaceMesh();
            s.Vertices = vertices.ToArray();
            s.Normals = normals.ToArray();
            s.Triangles = triangles.ToArray();
            return s;
        }

        public static SurfaceMesh Ellipsoid(Vector3 center, Vector3 radii, int rings, int sectors)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s <= sectors; s++)
                {
                    float theta = 2f * Mathf.PI * s / sectors;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(center + Vector3.Scale(dir, radii));
                    normals.Add(new Vector3(dir.x / radii.x, dir.y / radii.y, dir.z / radii.z).normalized);
                }
            }

            int row = sectors + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sectors; s++)
                {
                    int a = r * row + s;
                    int b = a + row;
                    tris.Add(a); tris.Add(b); tris.Add(b + 1);
                    tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
                }
            }
            return FromLists(verts, normals, tris);
        }

        private static Vector3[] ComputeNormals(Vector3[] vertices, int[] triangles)
        {
            Vector3[] normals = new Vector3[vertices.Length];
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 face = Vector3.Cross(vertices[triangles[t + 1]] - vertices[triangles[t]],
                                             vertices[triangles[t + 2]] - vertices[triangles[t]]);
                normals[triangles[t]] += face;
                normals[triangles[t + 1]] += face;
                normals[triangles[t + 2]] += face;
            }
            for (int i = 0; i < normals.Length; i++)
                normals[i] = normals[i].sqrMagnitude > 1e-12f ? normals[i].normalized : Vector3.up;
            return normals;
        }

        public static Vector3 ClosestPointOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c, out Vector3 bary)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) { bary = new Vector3(1f, 0f, 0f); return a; }

            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) { bary = new Vector3(0f, 1f, 0f); return b; }

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f)
            {
                float v = d1 / (d1 - d3);
                bary = new Vector3(1f - v, v, 0f);
                return a + ab * v;
            }

            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) { bary = new Vector3(0f, 0f, 1f); return c; }

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f)
            {
                float w = d2 / (d2 - d6);
                bary = new Vector3(1f - w, 0f, w);
                return a + ac * w;
            }

            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f)
            {
                float w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                bary = new Vector3(0f, 1f - w, w);
                return b + (c - b) * w;
            }

            float denom = 1f / (va + vb + vc);
            float v2 = vb * denom, w2 = vc * denom;
            bary = new Vector3(1f - v2 - w2, v2, w2);
            return a + ab * v2 + ac * w2;
        }
    }
}
