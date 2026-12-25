using System.Collections.Generic;
using UnityEngine;

namespace RndSlimeMod.Content
{
    internal struct SpotSpec
    {
        public int Center;
        public float Radius;
        public float Elongation;
        public float Angle;
    }

    internal static class SpotKit
    {
        public static readonly Color32 SpotColor = new Color32(45, 42, 70, 255);

        private const int Rings = 4;
        private const int Segments = 24;
        public static Material SlimeBodyMaterial()
        {
            try
            {
                SlimeDefinition pink = SRSingleton<GameContext>.Instance.SlimeDefinitions
                    .GetSlimeByIdentifiableId(Identifiable.Id.PINK_SLIME);
                Material[] mats = pink.AppearancesDefault[0].Structures[0].DefaultMaterials;
                if (mats != null && mats.Length > 0)
                    return mats[0];
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[RndSlimeMod] Could not get slime body material: " + e.Message);
            }
            return null;
        }

        public static Material Tinted(Material source, Color32 top, Color32 middle, Color32 bottom, float gloss = -1f)
        {
            Material material;
            if (source != null)
            {
                material = Look.Recolor(source, top, middle, bottom);
                material.SetColor("_SpecColor", new Color32(80, 80, 80, 255));
                material.SetColor("_AmmoColor", middle);
                material.SetColor("_EmissiveColor", Color.black);
                if (gloss >= 0f && material.HasProperty("_Gloss"))
                    material.SetFloat("_Gloss", gloss);
            }
            else
            {
                material = new Material(Shader.Find("Sprites/Default"));
                material.color = middle;
            }
            return material;
        }

        public static Material MakeMaterial(Material source)
        {
            Material material = Tinted(source, SpotColor, SpotColor, SpotColor);
            material.name = "RndSpotMaterial";
            return material;
        }

        private static Material decalMaterial;
        private static bool decalSearched;
        private static Texture2D dotTexture;

        private static readonly string[] DecalShaders =
        {"Unlit/Transparent", "Legacy Shaders/Transparent/Diffuse", "Sprites/Default", "UI/Default"};

        public static Material DecalMaterial()
        {
            if (decalSearched)
                return decalMaterial;
            decalSearched = true;

            foreach (string name in DecalShaders)
            {
                Shader shader = Shader.Find(name);
                if (shader == null)
                    continue;

                decalMaterial = new Material(shader);
                decalMaterial.name = "RndSpotDecal";
                decalMaterial.mainTexture = DotTexture();
                if (decalMaterial.HasProperty("_Color"))
                    decalMaterial.SetColor("_Color", Color.white);
                decalMaterial.renderQueue = 3100;
                return decalMaterial;
            }

            Debug.LogWarning("[RndSlimeMod] No transparent shader found for spot decals, using the geometry fallback.");
            return null;
        }

        private static Texture2D DotTexture()
        {
            if (dotTexture != null)
                return dotTexture;

            const int Size = 128;
            Color32[] pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x + 0.5f) / Size - 0.5f;
                    float dy = (y + 0.5f) / Size - 0.5f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((0.46f - distance) / 0.05f);
                    pixels[y * Size + x] = new Color32(SpotColor.r, SpotColor.g, SpotColor.b, (byte)(alpha * 255f));
                }
            }

            dotTexture = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            dotTexture.name = "RndDot";
            dotTexture.wrapMode = TextureWrapMode.Clamp;
            dotTexture.filterMode = FilterMode.Bilinear;
            dotTexture.SetPixels32(pixels);
            dotTexture.Apply(false);
            return dotTexture;
        }
        public static void Measure(Vector3[] points, out Vector3 center, out float radius)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < points.Length; i++)
                sum += points[i];
            center = points.Length > 0 ? sum / points.Length : Vector3.zero;

            float distance = 0f;
            for (int i = 0; i < points.Length; i++)
                distance += (points[i] - center).magnitude;
            radius = points.Length > 0 ? distance / points.Length : 0f;
        }
        public static List<int> Pick(Vector3[] dirs, Vector3[] points, float radius, System.Random rng, int count,
            float minSeparation, System.Func<Vector3, bool> allowed)
        {
            var chosen = new List<int>();
            float minDistance = radius * minSeparation;

            for (int attempt = 0; attempt < 500 && chosen.Count < count; attempt++)
            {
                Vector3 want = RandomDirection(rng);
                if (!allowed(want))
                    continue;

                int best = 0;
                float bestDot = -2f;
                for (int i = 0; i < dirs.Length; i++)
                {
                    float d = Vector3.Dot(dirs[i], want);
                    if (d > bestDot) { bestDot = d; best = i; }
                }

                bool tooClose = false;
                foreach (int other in chosen)
                {
                    if ((points[best] - points[other]).sqrMagnitude < minDistance * minDistance)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (!tooClose)
                    chosen.Add(best);
            }
            return chosen;
        }
        public static List<SpotSpec> MakeSpecs(IList<int> chosen, float bodyRadius, float minSize, float maxSize,
            float minStretch, float maxStretch, System.Random rng)
        {
            var specs = new List<SpotSpec>(chosen.Count);
            foreach (int index in chosen)
            {
                specs.Add(new SpotSpec
                {
                    Center = index,
                    Radius = bodyRadius * (minSize + (maxSize - minSize) * (float)rng.NextDouble()),
                    Elongation = minStretch + (maxStretch - minStretch) * (float)rng.NextDouble(),
                    Angle = (float)rng.NextDouble() * 180f
                });
            }
            return specs;
        }

        public static Vector3 RandomDirection(System.Random rng)
        {
            double z = rng.NextDouble() * 2.0 - 1.0;
            double angle = rng.NextDouble() * System.Math.PI * 2.0;
            double r = System.Math.Sqrt(1.0 - z * z);
            return new Vector3((float)(r * System.Math.Cos(angle)), (float)z, (float)(r * System.Math.Sin(angle)));
        }
        public static Mesh BuildDecals(SurfaceMesh surface, IList<SpotSpec> specs, Matrix4x4[] bindposes,
            Vector3 bodyCenter, float lift)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            var weights = surface.Weights != null ? new List<BoneWeight>() : null;

            AppendDecals(surface, specs, bodyCenter, lift, verts, norms, weights, tris);
            if (verts.Count == 0)
                return null;

            MeshKit.FixOutward(verts, norms, tris);

            Mesh mesh = new Mesh();
            mesh.name = "RndSpots";
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            if (weights != null && bindposes != null)
            {
                mesh.boneWeights = weights.ToArray();
                mesh.bindposes = bindposes;
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildTriangleDecals(SurfaceMesh s, IList<SpotSpec> specs, Matrix4x4[] bindposes,
            Vector3 bodyCenter, float lift)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var colors = s.Colors != null ? new List<Color>() : null;
            var weights = s.Weights != null ? new List<BoneWeight>() : null;

            foreach (SpotSpec spec in specs)
                AppendTriangleDecal(s, spec, bodyCenter, lift, verts, norms, uvs, colors, weights, tris);

            if (verts.Count == 0)
                return null;

            Mesh mesh = new Mesh();
            mesh.name = "RndSpots";
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            if (colors != null)
                mesh.SetColors(colors);
            if (weights != null && bindposes != null)
            {
                mesh.boneWeights = weights.ToArray();
                mesh.bindposes = bindposes;
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AppendTriangleDecal(SurfaceMesh s, SpotSpec spec, Vector3 bodyCenter, float lift,
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color> colors, List<BoneWeight> weights,
            List<int> tris)
        {
            Vector3 p0 = s.Vertices[spec.Center];
            Vector3 n0 = s.Normals[spec.Center].normalized;
            if (Vector3.Dot(n0, p0 - bodyCenter) < 0f)
                n0 = -n0;

            Vector3 helper = Mathf.Abs(n0.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 t1 = Quaternion.AngleAxis(spec.Angle, n0) * Vector3.Cross(n0, helper).normalized;
            Vector3 t2 = Vector3.Cross(n0, t1);

            float stretch = Mathf.Sqrt(Mathf.Max(1f, spec.Elongation));
            float a = spec.Radius * stretch;
            float b = spec.Radius / stretch;
            float reach = Mathf.Max(a, b) * 4f;

            for (int t = 0; t < s.Triangles.Length; t += 3)
            {
                int i0 = s.Triangles[t], i1 = s.Triangles[t + 1], i2 = s.Triangles[t + 2];
                Vector3 v0 = s.Vertices[i0], v1 = s.Vertices[i1], v2 = s.Vertices[i2];
                Vector3 faceNormal = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                if (Vector3.Dot(faceNormal, (v0 + v1 + v2) / 3f - bodyCenter) < 0f)
                    faceNormal = -faceNormal;
                if (Vector3.Dot(faceNormal, n0) < 0.55f)
                    continue;

                Vector3 bary;
                Vector3 nearest = SurfaceMesh.ClosestPointOnTriangle(p0, v0, v1, v2, out bary);
                if ((nearest - p0).sqrMagnitude > reach * reach)
                    continue;

                Vector2 q0 = PlanePoint(v0 - p0, t1, t2, a, b);
                Vector2 q1 = PlanePoint(v1 - p0, t1, t2, a, b);
                Vector2 q2 = PlanePoint(v2 - p0, t1, t2, a, b);
                if (!TriangleTouchesUnitDisc(q0, q1, q2, 1.05f))
                    continue;

                int[] ids = { i0, i1, i2 };
                Vector2[] plane = { q0, q1, q2 };
                int start = verts.Count;
                for (int k = 0; k < 3; k++)
                {
                    int id = ids[k];
                    Vector3 normal = s.Normals[id].normalized;
                    verts.Add(s.Vertices[id] + normal * lift);
                    norms.Add(normal);
                    uvs.Add(new Vector2(0.5f + plane[k].x * 0.5f, 0.5f + plane[k].y * 0.5f));
                    if (colors != null) colors.Add(s.Colors[id]);
                    if (weights != null) weights.Add(s.Weights[id]);
                    tris.Add(start + k);
                }
            }
        }

        private static Vector2 PlanePoint(Vector3 offset, Vector3 t1, Vector3 t2, float a, float b)
        {
            return new Vector2(Vector3.Dot(offset, t1) / a, Vector3.Dot(offset, t2) / b);
        }

        private static bool TriangleTouchesUnitDisc(Vector2 a, Vector2 b, Vector2 c, float r)
        {
            float d1 = Cross(b - a, -a), d2 = Cross(c - b, -b), d3 = Cross(a - c, -c);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            if (!(hasNeg && hasPos))
                return true;

            return DistanceToSegment(a, b) < r || DistanceToSegment(b, c) < r || DistanceToSegment(c, a) < r;
        }

        private static float Cross(Vector2 u, Vector2 v)
        {
            return u.x * v.y - u.y * v.x;
        }

        private static float DistanceToSegment(Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSq = ab.sqrMagnitude;
            float t = lengthSq > 1e-12f ? Mathf.Clamp01(Vector2.Dot(-a, ab) / lengthSq) : 0f;
            return (a + ab * t).magnitude;
        }

        public sealed class DecalAttributes
        {
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<Vector2> Uv2 = new List<Vector2>();
            public readonly List<Vector4> Tangents = new List<Vector4>();
        }

        public static Mesh BuildProjectedMesh(SurfaceMesh surface, IList<SpotSpec> specs, Vector3 bodyCenter, float lift)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            var attrs = new DecalAttributes();

            AppendDecals(surface, specs, bodyCenter, lift, verts, norms, null, tris, attrs);
            if (verts.Count == 0)
                return null;

            MeshKit.FixOutward(verts, norms, tris);

            Mesh mesh = new Mesh();
            mesh.name = "RndSpots";
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            if (attrs.Uv.Count == verts.Count) mesh.SetUVs(0, attrs.Uv);
            if (attrs.Uv2.Count == verts.Count) mesh.SetUVs(1, attrs.Uv2);
            if (attrs.Colors.Count == verts.Count) mesh.SetColors(attrs.Colors);
            if (attrs.Tangents.Count == verts.Count) mesh.SetTangents(attrs.Tangents);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static void AppendDecals(SurfaceMesh surface, IList<SpotSpec> specs, Vector3 bodyCenter, float lift,
            List<Vector3> verts, List<Vector3> norms, List<BoneWeight> weights, List<int> tris,
            DecalAttributes attrs = null)
        {
            foreach (SpotSpec spec in specs)
                AppendDecal(surface, spec, bodyCenter, lift, verts, norms, weights, tris, attrs);
        }

        private static void AppendDecal(SurfaceMesh s, SpotSpec spec, Vector3 bodyCenter, float lift,
            List<Vector3> verts, List<Vector3> norms, List<BoneWeight> weights, List<int> tris,
            DecalAttributes attrs)
        {
            Vector3 p0 = s.Vertices[spec.Center];
            Vector3 n0 = s.Normals[spec.Center].normalized;
            if (Vector3.Dot(n0, p0 - bodyCenter) < 0f)
                n0 = -n0;
            Vector3 helper = Mathf.Abs(n0.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 t1 = Quaternion.AngleAxis(spec.Angle, n0) * Vector3.Cross(n0, helper).normalized;
            Vector3 t2 = Vector3.Cross(n0, t1);

            float stretch = Mathf.Sqrt(Mathf.Max(1f, spec.Elongation));
            float a = spec.Radius * stretch;
            float b = spec.Radius / stretch;

            float reach = Mathf.Max(a, b) * 3f;
            float reachSq = reach * reach;
            var candidates = new List<int>();
            for (int t = 0; t < s.Triangles.Length; t += 3)
            {
                Vector3 v0 = s.Vertices[s.Triangles[t]];
                Vector3 v1 = s.Vertices[s.Triangles[t + 1]];
                Vector3 v2 = s.Vertices[s.Triangles[t + 2]];
                if ((v0 - p0).sqrMagnitude < reachSq || (v1 - p0).sqrMagnitude < reachSq ||
                    (v2 - p0).sqrMagnitude < reachSq || ((v0 + v1 + v2) / 3f - p0).sqrMagnitude < reachSq)
                    candidates.Add(t);
            }
            if (candidates.Count == 0)
                return;

            int start = verts.Count;
            AddProjected(s, candidates, p0, lift, verts, norms, weights, attrs);

            for (int r = 1; r <= Rings; r++)
            {
                float rho = r / (float)Rings;
                for (int k = 0; k < Segments; k++)
                {
                    float phi = 2f * Mathf.PI * k / Segments;
                    Vector3 q = p0 + t1 * (Mathf.Cos(phi) * a * rho) + t2 * (Mathf.Sin(phi) * b * rho);
                    AddProjected(s, candidates, q, lift, verts, norms, weights, attrs);
                }
            }

            for (int k = 0; k < Segments; k++)
            {
                int next = (k + 1) % Segments;
                tris.Add(start);
                tris.Add(start + 1 + k);
                tris.Add(start + 1 + next);
            }
            for (int r = 2; r <= Rings; r++)
            {
                for (int k = 0; k < Segments; k++)
                {
                    int next = (k + 1) % Segments;
                    int i0 = start + 1 + (r - 2) * Segments + k;
                    int i1 = start + 1 + (r - 2) * Segments + next;
                    int j0 = start + 1 + (r - 1) * Segments + k;
                    int j1 = start + 1 + (r - 1) * Segments + next;
                    tris.Add(i0); tris.Add(j0); tris.Add(j1);
                    tris.Add(i0); tris.Add(j1); tris.Add(i1);
                }
            }
        }

        private static void AddProjected(SurfaceMesh s, List<int> candidates, Vector3 q, float lift,
            List<Vector3> verts, List<Vector3> norms, List<BoneWeight> weights, DecalAttributes attrs)
        {
            float best = float.MaxValue;
            int bestTri = candidates[0];
            Vector3 bestPoint = q;
            Vector3 bestBary = new Vector3(1f, 0f, 0f);

            foreach (int t in candidates)
            {
                Vector3 bary;
                Vector3 point = SurfaceMesh.ClosestPointOnTriangle(q,
                    s.Vertices[s.Triangles[t]], s.Vertices[s.Triangles[t + 1]], s.Vertices[s.Triangles[t + 2]], out bary);
                float d = (point - q).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    bestTri = t;
                    bestPoint = point;
                    bestBary = bary;
                }
            }

            int i0 = s.Triangles[bestTri], i1 = s.Triangles[bestTri + 1], i2 = s.Triangles[bestTri + 2];
            Vector3 normal = (s.Normals[i0] * bestBary.x + s.Normals[i1] * bestBary.y + s.Normals[i2] * bestBary.z).normalized;

            verts.Add(bestPoint + normal * lift);
            norms.Add(normal);
            if (weights != null)
                weights.Add(BlendWeights(s.Weights[i0], s.Weights[i1], s.Weights[i2], bestBary));

            if (attrs != null)
            {
                if (s.Colors != null)
                    attrs.Colors.Add(s.Colors[i0] * bestBary.x + s.Colors[i1] * bestBary.y + s.Colors[i2] * bestBary.z);
                if (s.Uv != null)
                    attrs.Uv.Add(s.Uv[i0] * bestBary.x + s.Uv[i1] * bestBary.y + s.Uv[i2] * bestBary.z);
                if (s.Uv2 != null)
                    attrs.Uv2.Add(s.Uv2[i0] * bestBary.x + s.Uv2[i1] * bestBary.y + s.Uv2[i2] * bestBary.z);
                if (s.Tangents != null)
                {
                    Vector4 t = s.Tangents[i0] * bestBary.x + s.Tangents[i1] * bestBary.y + s.Tangents[i2] * bestBary.z;
                    Vector3 axis = new Vector3(t.x, t.y, t.z).normalized;
                    attrs.Tangents.Add(new Vector4(axis.x, axis.y, axis.z, s.Tangents[i0].w));
                }
            }
        }

        private static BoneWeight BlendWeights(BoneWeight a, BoneWeight b, BoneWeight c, Vector3 bary)
        {
            int[] bones = new int[12];
            float[] values = new float[12];
            int n = 0;

            Accumulate(a, bary.x, bones, values, ref n);
            Accumulate(b, bary.y, bones, values, ref n);
            Accumulate(c, bary.z, bones, values, ref n);

            BoneWeight result = new BoneWeight();
            float total = 0f;
            int[] topBones = new int[4];
            float[] topValues = new float[4];

            for (int slot = 0; slot < 4; slot++)
            {
                int bestIndex = -1;
                float bestValue = 0f;
                for (int i = 0; i < n; i++)
                {
                    if (values[i] > bestValue) { bestValue = values[i]; bestIndex = i; }
                }
                if (bestIndex < 0) break;
                topBones[slot] = bones[bestIndex];
                topValues[slot] = bestValue;
                total += bestValue;
                values[bestIndex] = 0f;
            }

            if (total <= 1e-6f)
                return a;

            result.boneIndex0 = topBones[0]; result.weight0 = topValues[0] / total;
            result.boneIndex1 = topBones[1]; result.weight1 = topValues[1] / total;
            result.boneIndex2 = topBones[2]; result.weight2 = topValues[2] / total;
            result.boneIndex3 = topBones[3]; result.weight3 = topValues[3] / total;
            return result;
        }

        private static void Accumulate(BoneWeight w, float factor, int[] bones, float[] values, ref int n)
        {
            Add(w.boneIndex0, w.weight0 * factor, bones, values, ref n);
            Add(w.boneIndex1, w.weight1 * factor, bones, values, ref n);
            Add(w.boneIndex2, w.weight2 * factor, bones, values, ref n);
            Add(w.boneIndex3, w.weight3 * factor, bones, values, ref n);
        }

        private static void Add(int bone, float value, int[] bones, float[] values, ref int n)
        {
            if (value <= 0f)
                return;
            for (int i = 0; i < n; i++)
            {
                if (bones[i] == bone)
                {
                    values[i] += value;
                    return;
                }
            }
            if (n < bones.Length)
            {
                bones[n] = bone;
                values[n] = value;
                n++;
            }
        }
    }
}
