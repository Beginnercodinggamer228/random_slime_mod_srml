using SRML.SR;
using SRML.Utils;
using UnityEngine;

namespace RndSlimeMod.Content
{
    internal static class PlortContent
    {
        private static void AddSpots(GameObject prefab)
        {
            PlortSpotsBuilder.Attach(prefab);
        }
        public const float BasePrice = 250f;
        private const float Saturation = 225f;

        public static void Build(Sprite icon)
        {
            LookupDirector lookup = SRSingleton<GameContext>.Instance.LookupDirector;

            GameObject prefab = PrefabUtils.CopyPrefab(lookup.GetPrefab(Identifiable.Id.PINK_PLORT));
            prefab.name = "plortRng";
            prefab.GetComponent<Identifiable>().id = Ids.RNG_PLORT;
            prefab.GetComponent<Vacuumable>().size = Vacuumable.Size.NORMAL;

            MeshRenderer mesh = prefab.GetComponent<MeshRenderer>() ?? prefab.GetComponentInChildren<MeshRenderer>();
            if (mesh != null)
            {
                mesh.material = Look.Recolor(mesh.material,
                    new Color32(240, 236, 244, 255),
                    new Color32(200, 200, 230, 255),
                    new Color32(140, 140, 195, 255));
            }

            AddSpots(prefab);

            LookupRegistry.RegisterIdentifiablePrefab(prefab);
            LookupRegistry.RegisterVacEntry(Ids.RNG_PLORT, new Color32(200, 200, 230, 225), icon);
            AmmoRegistry.RegisterAmmoPrefab(PlayerState.AmmoMode.DEFAULT, prefab);
            AmmoRegistry.RegisterSiloAmmo(
                type => type == SiloStorage.StorageType.NON_SLIMES || type == SiloStorage.StorageType.PLORT,
                Ids.RNG_PLORT);
            AmmoRegistry.RegisterRefineryResource(Ids.RNG_PLORT);
            DroneRegistry.RegisterBasicTarget(Ids.RNG_PLORT);
            PlortRegistry.RegisterPlort(Ids.RNG_PLORT, BasePrice, Saturation);
        }
    }

    internal static class PlortSpotsBuilder
    {
        private const int SpotCount = 10;
        private const float MinSize = 0.14f;
        private const float MaxSize = 0.26f;
        private const float MinStretch = 1.3f;
        private const float MaxStretch = 1.8f;
        private const float MinSeparation = 0.6f;
        private const float Lift = 0.006f;
        private const int Seed = 20250102;

        public static void Attach(GameObject plort)
        {
            MeshFilter filter = plort.GetComponentInChildren<MeshFilter>(true);
            MeshRenderer renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
            if (filter == null || filter.sharedMesh == null || renderer == null)
            {
                Debug.LogWarning("[RndSlimeMod] Plort: no MeshFilter/MeshRenderer, spots skipped.");
                return;
            }

            Mesh source = filter.sharedMesh;

            SurfaceMesh surface = SurfaceMesh.FromMesh(source, false, true);
            bool readable = surface != null;
            if (!readable)
            {
                Bounds b = source.bounds;
                surface = SurfaceMesh.Ellipsoid(b.center, b.extents * 0.92f, 16, 28);
            }

            Vector3 center;
            float radius;
            SpotKit.Measure(surface.Vertices, out center, out radius);
            if (radius < 1e-5f)
                return;

            Vector3[] dirs = new Vector3[surface.Vertices.Length];
            for (int i = 0; i < dirs.Length; i++)
                dirs[i] = (surface.Vertices[i] - center).normalized;

            System.Random rng = new System.Random(Seed);
            System.Collections.Generic.List<int> chosen =
                SpotKit.Pick(dirs, surface.Vertices, radius, rng, SpotCount, MinSeparation, dir => true);
            System.Collections.Generic.List<SpotSpec> specs =
                SpotKit.MakeSpecs(chosen, radius, MinSize, MaxSize, MinStretch, MaxStretch, rng);

            if (readable)
            {
                Mesh projected = SpotKit.BuildProjectedMesh(surface, specs, center, radius * Lift);
                if (projected == null)
                    return;
                Material plortLook = SpotKit.MakeMaterial(renderer.sharedMaterial ?? SpotKit.SlimeBodyMaterial());
                MergeIntoPlort(filter, renderer, projected, plortLook);
                return;
            }
            Material decal = SpotKit.DecalMaterial();
            Mesh fallback = decal != null
                ? SpotKit.BuildTriangleDecals(surface, specs, null, center, radius * Lift)
                : SpotKit.BuildDecals(surface, specs, null, center, radius * Lift);
            if (fallback == null)
                return;
            AttachSeparately(filter, fallback,
                decal != null ? decal : SpotKit.MakeMaterial(SpotKit.SlimeBodyMaterial() ?? renderer.sharedMaterial));
        }

        private static void MergeIntoPlort(MeshFilter filter, MeshRenderer renderer, Mesh spots, Material spotMaterial)
        {
            Mesh body = filter.sharedMesh;
            int bodyCount = body.vertexCount;
            int spotCount = spots.vertexCount;
            int total = bodyCount + spotCount;

            Vector3[] vertices = new Vector3[total];
            body.vertices.CopyTo(vertices, 0);
            spots.vertices.CopyTo(vertices, bodyCount);

            Vector3[] normals = new Vector3[total];
            if (body.normals.Length == bodyCount) body.normals.CopyTo(normals, 0);
            spots.normals.CopyTo(normals, bodyCount);

            Vector2[] uv = new Vector2[total];
            if (body.uv.Length == bodyCount) body.uv.CopyTo(uv, 0);
            spots.uv.CopyTo(uv, bodyCount);

            Color[] colors = null;
            if (body.colors.Length == bodyCount)
            {
                colors = new Color[total];
                body.colors.CopyTo(colors, 0);
                Color[] spotColors = spots.colors;
                for (int i = 0; i < spotCount; i++)
                {
                    Color c = spotColors.Length == spotCount ? spotColors[i] : Color.white;
                    colors[bodyCount + i] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            Vector4[] tangents = null;
            if (body.tangents.Length == bodyCount)
            {
                tangents = new Vector4[total];
                body.tangents.CopyTo(tangents, 0);
                Vector4[] spotTangents = spots.tangents;
                for (int i = 0; i < spotCount; i++)
                    tangents[bodyCount + i] = spotTangents.Length == spotCount ? spotTangents[i] : new Vector4(1f, 0f, 0f, 1f);
            }

            var uv2 = new System.Collections.Generic.List<Vector2>();
            body.GetUVs(1, uv2);
            bool hasUv2 = uv2.Count == bodyCount;
            if (hasUv2)
            {
                var spotUv2 = new System.Collections.Generic.List<Vector2>();
                spots.GetUVs(1, spotUv2);
                for (int i = 0; i < spotCount; i++)
                    uv2.Add(spotUv2.Count == spotCount ? spotUv2[i] : Vector2.zero);
            }

            Mesh merged = new Mesh();
            merged.name = body.name + "_spots";
            merged.vertices = vertices;
            merged.normals = normals;
            merged.uv = uv;
            if (colors != null) merged.colors = colors;
            if (tangents != null) merged.tangents = tangents;
            if (hasUv2) merged.SetUVs(1, uv2);

            int subMeshes = body.subMeshCount;
            merged.subMeshCount = subMeshes + 1;
            for (int i = 0; i < subMeshes; i++)
                merged.SetTriangles(body.GetTriangles(i), i);

            int[] spotTriangles = spots.triangles;
            for (int i = 0; i < spotTriangles.Length; i++)
                spotTriangles[i] += bodyCount;
            merged.SetTriangles(spotTriangles, subMeshes);
            merged.RecalculateBounds();

            Material[] original = renderer.sharedMaterials;
            Material[] materials = new Material[subMeshes + 1];
            for (int i = 0; i < subMeshes; i++)
                materials[i] = original.Length > 0 ? original[Mathf.Min(i, original.Length - 1)] : spotMaterial;
            materials[subMeshes] = spotMaterial;

            filter.sharedMesh = merged;
            renderer.sharedMaterials = materials;
        }

        private static void AttachSeparately(MeshFilter filter, Mesh spots, Material spotMaterial)
        {
            GameObject holder = new GameObject("RndPlortSpots");
            holder.layer = filter.gameObject.layer;
            holder.transform.SetParent(filter.transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = spots;

            MeshRenderer spotRenderer = holder.AddComponent<MeshRenderer>();
            spotRenderer.sharedMaterial = spotMaterial;
            spotRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            spotRenderer.receiveShadows = false;
        }
    }

    internal static class Look
    {
        public static Material Recolor(Material source, Color32 top, Color32 middle, Color32 bottom)
        {
            Material copy = UnityEngine.Object.Instantiate(source);
            copy.SetColor("_TopColor", top);
            copy.SetColor("_MiddleColor", middle);
            copy.SetColor("_BottomColor", bottom);
            if (!copy.HasProperty("_TopColor") && copy.HasProperty("_Color"))
                copy.SetColor("_Color", middle);
            return copy;
        }
    }
}
