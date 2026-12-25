using System.Collections.Generic;
using UnityEngine;

namespace RndSlimeMod.Content
{
    internal sealed class FruitStyle
    {
        public float Scale = 1f;
        public float Squash = 0.92f;
        public int LobeCount = 5;
        public float LobeAmplitude = 0.07f;
        public float Wrinkle = 0f;
        public int LeafCount = 7;
        public float LeafLength = 0.34f;
        public float LeafWidth = 0.085f;
        public float TallTilt = 34f;
        public float LowTilt = 62f;
        public float BudSize = 0.11f;
        public int SpotCount = 12;
        public float SpotMin = 0.14f;
        public float SpotMax = 0.26f;

        public static readonly FruitStyle Fresh = new FruitStyle();

        public static readonly FruitStyle Dried = new FruitStyle
        {
            Scale = 0.86f,
            Squash = 0.80f,
            LobeCount = 7,
            LobeAmplitude = 0.035f,
            Wrinkle = 0.06f,
            LeafCount = 6,
            LeafLength = 0.20f,
            LeafWidth = 0.06f,
            TallTilt = 72f,
            LowTilt = 88f,
            BudSize = 0.07f,
            SpotCount = 12,
            SpotMin = 0.12f,
            SpotMax = 0.22f
        };
    }

    internal static class MeshKit
    {
        public const float FruitSquash = 0.92f;

        public static Mesh Fruit(float diameter, FruitStyle style, int seed)
        {
            float radius = diameter * 0.5f;
            float bodyBottom = -style.Squash * style.Scale * radius;
            float shift = -FruitSquash * radius - bodyBottom;

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var skin = new List<int>();
            var leavesDark = new List<int>();
            var leavesBright = new List<int>();
            var spots = new List<int>();

            AddBody(verts, normals, uvs, skin, radius, style, shift, 22, 40);
            SurfaceMesh body = SurfaceMesh.FromLists(verts, normals, skin);
            Vector3 bodyCenter = new Vector3(0f, shift, 0f);

            float leafLength = diameter * style.LeafLength;
            Vector3 leafScale = new Vector3(diameter * style.LeafWidth, leafLength, diameter * 0.03f);
            Vector3 crown = new Vector3(0f, shift + radius * style.Squash * style.Scale * 0.9f, 0f);

            for (int i = 0; i < style.LeafCount; i++)
            {
                bool tall = i % 2 == 0;
                float yaw = 360f * i / style.LeafCount + (tall ? 0f : 14f);
                float tilt = tall ? style.TallTilt : style.LowTilt;
                float size = tall ? 1f : 0.72f;

                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, -tilt);
                Vector3 center = crown + rotation * new Vector3(0f, leafLength * size * 0.92f, 0f);
                AddEllipsoid(verts, normals, tall ? leavesDark : leavesBright, 8, 12, leafScale * size, rotation, center);
            }

            float budSize = diameter * style.BudSize;
            AddEllipsoid(verts, normals, leavesBright, 10, 14, Vector3.one * budSize, Quaternion.identity,
                crown + new Vector3(0f, budSize * 0.35f, 0f));

            System.Random rng = new System.Random(seed);
            Vector3[] bodyVerts = body.Vertices;
            Vector3[] dirs = new Vector3[bodyVerts.Length];
            for (int i = 0; i < dirs.Length; i++)
                dirs[i] = (bodyVerts[i] - bodyCenter).normalized;

            List<int> chosen = SpotKit.Pick(dirs, bodyVerts, radius, rng, style.SpotCount, 0.62f, dir => dir.y < 0.72f);
            List<SpotSpec> specs = SpotKit.MakeSpecs(chosen, radius * style.Scale, style.SpotMin, style.SpotMax, 1f, 1.25f, rng);
            SpotKit.AppendDecals(body, specs, bodyCenter, radius * 0.012f, verts, normals, null, spots);

            return Assemble("RndDifrut" + (style == FruitStyle.Dried ? "Dried" : "Fresh"), verts, normals, uvs,
                new[] { skin, leavesDark, leavesBright, spots });
        }

        private static Vector3 BodyPoint(float phi, float theta, float radius, FruitStyle style, float shift)
        {
            float sinPhi = Mathf.Sin(phi);
            float lobe = 1f + style.LobeAmplitude * Mathf.Cos(theta * style.LobeCount) * sinPhi;
            if (style.Wrinkle > 0f)
                lobe += style.Wrinkle * Mathf.Sin(theta * 9f + phi * 5f) * Mathf.Sin(phi * 3f) * sinPhi;

            float r = radius * style.Scale;
            return new Vector3(
                sinPhi * Mathf.Cos(theta) * lobe * r,
                Mathf.Cos(phi) * style.Squash * r + shift,
                sinPhi * Mathf.Sin(theta) * lobe * r);
        }

        private static void AddBody(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris,
            float radius, FruitStyle style, float shift, int rings, int sectors)
        {
            const float Eps = 0.002f;
            int start = verts.Count;
            Vector3 center = new Vector3(0f, shift, 0f);

            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s <= sectors; s++)
                {
                    float theta = 2f * Mathf.PI * s / sectors;
                    Vector3 p = BodyPoint(phi, theta, radius, style, shift);

                    Vector3 dTheta = BodyPoint(phi, theta + Eps, radius, style, shift) - BodyPoint(phi, theta - Eps, radius, style, shift);
                    Vector3 dPhi = BodyPoint(phi + Eps, theta, radius, style, shift) - BodyPoint(phi - Eps, theta, radius, style, shift);
                    Vector3 n = Vector3.Cross(dTheta, dPhi);
                    if (n.sqrMagnitude < 1e-14f)
                        n = new Vector3(0f, Mathf.Cos(phi) >= 0f ? 1f : -1f, 0f);
                    n.Normalize();
                    if (Vector3.Dot(n, p - center) < 0f)
                        n = -n;

                    verts.Add(p);
                    normals.Add(n);
                    uvs.Add(new Vector2(s / (float)sectors, (Mathf.Cos(phi) + 1f) * 0.5f));
                }
            }

            int row = sectors + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sectors; s++)
                {
                    int a = start + r * row + s;
                    int b = a + row;
                    tris.Add(a); tris.Add(b); tris.Add(b + 1);
                    tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
                }
            }
        }

        private static void AddEllipsoid(List<Vector3> verts, List<Vector3> normals, List<int> tris,
            int rings, int sectors, Vector3 scale, Quaternion rotation, Vector3 offset)
        {
            int start = verts.Count;

            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s <= sectors; s++)
                {
                    float theta = 2f * Mathf.PI * s / sectors;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));

                    verts.Add(rotation * Vector3.Scale(dir, scale) + offset);
                    normals.Add(rotation * new Vector3(dir.x / scale.x, dir.y / scale.y, dir.z / scale.z).normalized);
                }
            }

            int row = sectors + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sectors; s++)
                {
                    int a = start + r * row + s;
                    int b = a + row;
                    tris.Add(a); tris.Add(b); tris.Add(b + 1);
                    tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
                }
            }
        }

        private static Mesh Assemble(string name, List<Vector3> verts, List<Vector3> normals, List<Vector2> bodyUvs, List<int>[] submeshes)
        {
            var uvs = new List<Vector2>(verts.Count);
            uvs.AddRange(bodyUvs);
            while (uvs.Count < verts.Count)
                uvs.Add(Vector2.zero);

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = submeshes.Length;

            for (int i = 0; i < submeshes.Length; i++)
            {
                FixWinding(verts, normals, submeshes[i]);
                mesh.SetTriangles(submeshes[i], i);
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        public static void FixOutward(List<Vector3> verts, List<Vector3> normals, List<int> tris)
        {
            FixWinding(verts, normals, tris);
        }

        private static void FixWinding(List<Vector3> verts, List<Vector3> normals, List<int> tris)
        {
            for (int k = 0; k < tris.Count; k += 3)
            {
                Vector3 v0 = verts[tris[k]];
                Vector3 geometric = Vector3.Cross(verts[tris[k + 1]] - v0, verts[tris[k + 2]] - v0);
                Vector3 expected = normals[tris[k]] + normals[tris[k + 1]] + normals[tris[k + 2]];

                if (Vector3.Dot(geometric, expected) < 0f)
                {
                    int swap = tris[k + 1];
                    tris[k + 1] = tris[k + 2];
                    tris[k + 2] = swap;
                }
            }
        }
    }
}
