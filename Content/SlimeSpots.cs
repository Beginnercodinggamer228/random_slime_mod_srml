using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RndSlimeMod.Content
{
    internal class SlimeSpots : MonoBehaviour
    {
        private const int MinSpots = 10;
        private const int MaxSpots = 15;
        private const float MinSpotSize = 0.10f;
        private const float MaxSpotSize = 0.20f;
        private const float MinStretch = 1.0f;
        private const float MaxStretch = 1.35f;
        private const float MinSeparation = 0.45f;
        private const float Lift = 0.004f;
        private const float FallbackRadiusFactor = 0.78f;

        private static Material spotMaterial;

        private IEnumerator Start()
        {
            yield return null;
            Build();
        }

        private void Build()
        {
            SlimeAppearanceApplicator applicator = GetComponent<SlimeAppearanceApplicator>();
            if (applicator == null || transform.Find("RndSpots") != null)
                return;

            EnsureMaterial(applicator);

            long id = Identifiable.GetActorId(gameObject);
            System.Random rng = id != 0
                ? new System.Random(unchecked((int)(id ^ (id >> 32))))
                : new System.Random();
            int count = rng.Next(MinSpots, MaxSpots + 1);

            if (!BuildOnBodyMesh(applicator, rng, count))
                BuildOnCollider(rng, count);
        }

        private bool BuildOnBodyMesh(SlimeAppearanceApplicator applicator, System.Random rng, int count)
        {
            if (applicator.RootAppearanceObject == null)
                return false;

            SkinnedMeshRenderer body = null;
            foreach (SkinnedMeshRenderer r in applicator.RootAppearanceObject.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh == null) continue;
                if (body == null || r.sharedMesh.vertexCount > body.sharedMesh.vertexCount)
                    body = r;
            }
            if (body == null)
                return false;

            Mesh mesh = body.sharedMesh;
            SurfaceMesh surface = SurfaceMesh.FromMesh(mesh, true);
            Matrix4x4[] bind = mesh.isReadable ? mesh.bindposes : null;
            Transform[] bones = body.bones;

            if (surface == null || bind == null || bones == null || bones.Length != bind.Length || bones.Length == 0)
            {
                return false;
            }
            Matrix4x4[] skin = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                skin[i] = bones[i] != null ? bones[i].localToWorldMatrix * bind[i] : Matrix4x4.identity;

            int n = surface.Vertices.Length;
            Vector3[] world = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                BoneWeight w = surface.Weights[i];
                world[i] = Skin(skin, w.boneIndex0, w.weight0, surface.Vertices[i])
                         + Skin(skin, w.boneIndex1, w.weight1, surface.Vertices[i])
                         + Skin(skin, w.boneIndex2, w.weight2, surface.Vertices[i])
                         + Skin(skin, w.boneIndex3, w.weight3, surface.Vertices[i]);
            }

            Vector3 worldCenter;
            float worldRadius;
            SpotKit.Measure(world, out worldCenter, out worldRadius);
            if (worldRadius < 1e-4f)
                return false;

            Vector3[] dirs = new Vector3[n];
            for (int i = 0; i < n; i++)
                dirs[i] = transform.InverseTransformDirection(world[i] - worldCenter).normalized;

            List<int> chosen = SpotKit.Pick(dirs, world, worldRadius, rng, count, MinSeparation, IsPaintable);
            if (chosen.Count == 0)
                return false;

            Vector3 meshCenter;
            float meshRadius;
            SpotKit.Measure(surface.Vertices, out meshCenter, out meshRadius);

            List<SpotSpec> specs = SpotKit.MakeSpecs(chosen, meshRadius, MinSpotSize, MaxSpotSize, MinStretch, MaxStretch, rng);

            Material decal = SpotKit.DecalMaterial();
            Mesh spots = decal != null
                ? SpotKit.BuildTriangleDecals(surface, specs, bind, meshCenter, meshRadius * Lift)
                : SpotKit.BuildDecals(surface, specs, bind, meshCenter, meshRadius * Lift);
            if (spots == null)
                return false;

            GameObject holder = new GameObject("RndSpots");
            holder.layer = gameObject.layer;
            holder.transform.SetParent(transform, false);

            SkinnedMeshRenderer renderer = holder.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = spots;
            renderer.sharedMaterial = decal != null ? decal : spotMaterial;
            renderer.bones = bones;
            renderer.rootBone = body.rootBone;
            renderer.localBounds = body.localBounds;
            renderer.updateWhenOffscreen = false;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return true;
        }

        private void BuildOnCollider(System.Random rng, int count)
        {
            Vector3 center;
            float radius;

            SphereCollider sphere = GetComponent<SphereCollider>();
            CapsuleCollider capsule = GetComponent<CapsuleCollider>();
            if (sphere != null) { center = sphere.center; radius = sphere.radius; }
            else if (capsule != null) { center = capsule.center; radius = capsule.radius; }
            else
            {
                Debug.LogWarning("[RndSlimeMod] Spots: no readable body mesh and no collider, spots skipped.");
                return;
            }

            float r = radius * FallbackRadiusFactor;
            SurfaceMesh surface = SurfaceMesh.Ellipsoid(center, new Vector3(r, r * 0.9f, r), 16, 28);

            Vector3 surfaceCenter;
            float surfaceRadius;
            SpotKit.Measure(surface.Vertices, out surfaceCenter, out surfaceRadius);

            Vector3[] dirs = new Vector3[surface.Vertices.Length];
            for (int i = 0; i < dirs.Length; i++)
                dirs[i] = (surface.Vertices[i] - surfaceCenter).normalized;

            List<int> chosen = SpotKit.Pick(dirs, surface.Vertices, surfaceRadius, rng, count, MinSeparation, IsPaintable);
            List<SpotSpec> specs = SpotKit.MakeSpecs(chosen, surfaceRadius, MinSpotSize, MaxSpotSize, MinStretch, MaxStretch, rng);
            Material decal = SpotKit.DecalMaterial();
            Mesh spots = decal != null
                ? SpotKit.BuildTriangleDecals(surface, specs, null, surfaceCenter, surfaceRadius * Lift)
                : SpotKit.BuildDecals(surface, specs, null, surfaceCenter, surfaceRadius * Lift);
            if (spots == null)
                return;

            GameObject holder = new GameObject("RndSpots");
            holder.layer = gameObject.layer;
            holder.transform.SetParent(transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = spots;
            MeshRenderer renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = decal != null ? decal : spotMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static bool IsPaintable(Vector3 dir)
        {
            if (dir.y < -0.3f)
                return false;
            bool face = dir.z > 0.5f && dir.y > -0.45f && dir.y < 0.65f;
            return !face;
        }

        private static Vector3 Skin(Matrix4x4[] skin, int boneIndex, float weight, Vector3 vertex)
        {
            if (weight <= 0f || boneIndex < 0 || boneIndex >= skin.Length)
                return Vector3.zero;
            return skin[boneIndex].MultiplyPoint3x4(vertex) * weight;
        }

        private static void EnsureMaterial(SlimeAppearanceApplicator applicator)
        {
            Material body = null;
            if (applicator.Appearance != null && applicator.Appearance.Structures.Length > 0)
            {
                Material[] mats = applicator.Appearance.Structures[0].DefaultMaterials;
                if (mats != null && mats.Length > 0)
                    body = mats[0];
            }

            if (spotMaterial == null)
                spotMaterial = SpotKit.MakeMaterial(body);
        }
    }
}
