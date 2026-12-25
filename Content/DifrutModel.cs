using UnityEngine;
/*
 Why is this class even needed?              *
 I just don’t know how to make prefabs)
 And I barely managed to get it done this way
*/
namespace RndSlimeMod.Content
{
    internal static class DifrutModel
    {
        private const float SizeFactor = 1.0f;

        // live
        private static readonly Color32 SkinTop = new Color32(236, 170, 62, 255);
        private static readonly Color32 SkinMiddle = new Color32(208, 134, 54, 255);
        private static readonly Color32 SkinBottom = new Color32(158, 98, 48, 255);
        private static readonly Color32 LeafDark = new Color32(112, 30, 42, 255);
        private static readonly Color32 LeafBright = new Color32(190, 84, 40, 255);
        private static readonly Color32 SpotColor = new Color32(104, 30, 40, 255);
        //dead
        private static readonly Color32 DriedTop = new Color32(138, 96, 56, 255);
        private static readonly Color32 DriedMiddle = new Color32(112, 76, 46, 255);
        private static readonly Color32 DriedBottom = new Color32(82, 54, 36, 255);
        private static readonly Color32 DriedLeafDark = new Color32(66, 42, 30, 255);
        private static readonly Color32 DriedLeafBright = new Color32(104, 70, 42, 255);
        private static readonly Color32 DriedSpot = new Color32(54, 34, 28, 255);

        public static void Apply(GameObject fruit)
        {
            Renderer[] originals = fruit.GetComponentsInChildren<Renderer>(true);

            if (originals.Length == 0)
            {
                Debug.LogWarning("[RndSlimeMod] Difrut: template has no renderers, keeping the original look.");
                return;
            }

            float diameter;
            Vector3 position;
            bool hasSolidCollider;
            Place(fruit, originals, out diameter, out position, out hasSolidCollider);

            Material baseMaterial = SpotKit.SlimeBodyMaterial() ?? originals[0].sharedMaterial;
            Material[] freshMaterials =
            {
                SpotKit.Tinted(baseMaterial, SkinTop, SkinMiddle, SkinBottom, 0f),
                SpotKit.Tinted(baseMaterial, LeafDark, LeafDark, LeafDark, 0f),
                SpotKit.Tinted(baseMaterial, LeafBright, LeafBright, LeafBright, 0f),
                SpotKit.Tinted(baseMaterial, SpotColor, SpotColor, SpotColor, 0f)
            };
            Material[] driedMaterials =
            {
                SpotKit.Tinted(baseMaterial, DriedTop, DriedMiddle, DriedBottom, 0f),
                SpotKit.Tinted(baseMaterial, DriedLeafDark, DriedLeafDark, DriedLeafDark, 0f),
                SpotKit.Tinted(baseMaterial, DriedLeafBright, DriedLeafBright, DriedLeafBright, 0f),
                SpotKit.Tinted(baseMaterial, DriedSpot, DriedSpot, DriedSpot, 0f)
            };

            foreach (Renderer original in originals)
            {
                if (original.gameObject.name != "Shadow")
                    original.enabled = false;
            }

            GameObject visual = new GameObject("RndDifrutVisual");
            visual.layer = fruit.layer;
            visual.transform.SetParent(fruit.transform, false);
            visual.transform.localPosition = position;

            Mesh freshMesh = MeshKit.Fruit(diameter, FruitStyle.Fresh, 20250101);
            Mesh driedMesh = MeshKit.Fruit(diameter, FruitStyle.Dried, 20250102);

            visual.AddComponent<MeshFilter>().sharedMesh = freshMesh;
            MeshRenderer renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = freshMaterials;

            DifrutVisual look = visual.AddComponent<DifrutVisual>();
            look.FreshMesh = freshMesh;
            look.DriedMesh = driedMesh;
            look.FreshMaterials = freshMaterials;
            look.DriedMaterials = driedMaterials;

            ConfigureShadows(originals, renderer, freshMesh, position, diameter);
            ConfigurePhysics(fruit);
            ResourceCycle cycle = fruit.GetComponent<ResourceCycle>();
            if (cycle != null)
                cycle.toShake = visual.transform;

            if (!hasSolidCollider)
            {
                SphereCollider collider = fruit.AddComponent<SphereCollider>();
                collider.radius = diameter * 0.5f;
                collider.center = position;
            }
        }
        private static void ConfigurePhysics(GameObject fruit)
        {
            Rigidbody body = fruit.GetComponent<Rigidbody>();
            if (body == null)
                return;

            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxDepenetrationVelocity = 3f;
        }

        private static void ConfigureShadows(Renderer[] originals, MeshRenderer ours, Mesh freshMesh, Vector3 position, float diameter)
        {
            foreach (Renderer r in originals)
            {
                if (r.gameObject.name == "Shadow")
                    continue;
                ours.shadowCastingMode = r.shadowCastingMode;
                ours.receiveShadows = r.receiveShadows;
                break;
            }

            foreach (Renderer r in originals)
            {
                if (r.gameObject.name != "Shadow")
                    continue;

                MeshFilter filter = r.GetComponent<MeshFilter>();
                Vector3 meshSize = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds.size : Vector3.zero;

                if (filter == null || filter.sharedMesh == null)
                    continue;

                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)
                {
                    filter.sharedMesh = freshMesh;
                    r.transform.localPosition = position;
                    r.transform.localRotation = Quaternion.identity;
                    r.transform.localScale = Vector3.one;
                }
                else
                {
                    Vector3 size = Vector3.Scale(meshSize, r.transform.localScale);
                    float width = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                    if (width > 1e-5f)
                        r.transform.localScale *= diameter * 1.25f / width;
                    r.enabled = true;
                }
            }
        }
        private static void Place(GameObject fruit, Renderer[] originals, out float diameter, out Vector3 position, out bool hasSolidCollider)
        {
            float rootScale = fruit.transform.lossyScale.x > 1e-5f ? fruit.transform.lossyScale.x : 1f;
            diameter = 0f;
            position = Vector3.zero;
            hasSolidCollider = false;

            Collider chosen = null;
            foreach (Collider c in fruit.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger)
                    continue;
                hasSolidCollider = true;
                if (c is SphereCollider || c is CapsuleCollider || c is BoxCollider)
                {
                    chosen = c;
                    break;
                }
            }

            if (chosen != null)
            {
                float scale = chosen.transform.lossyScale.x / rootScale;
                Vector3 center;
                float radius;
                float halfHeight;

                SphereCollider sphere = chosen as SphereCollider;
                CapsuleCollider capsule = chosen as CapsuleCollider;
                BoxCollider box = (BoxCollider)(sphere == null && capsule == null ? chosen : null);

                if (sphere != null)
                {
                    center = sphere.center; radius = sphere.radius; halfHeight = radius;
                }
                else if (capsule != null)
                {
                    center = capsule.center; radius = capsule.radius;
                    halfHeight = capsule.direction == 1 ? Mathf.Max(capsule.height * 0.5f, radius) : radius;
                }
                else
                {
                    center = box.center;
                    radius = Mathf.Min(box.size.x, box.size.z) * 0.5f;
                    halfHeight = box.size.y * 0.5f;
                }

                Vector3 rootCenter = fruit.transform.InverseTransformPoint(chosen.transform.TransformPoint(center));
                diameter = radius * 2f * scale * SizeFactor;
                float bottom = rootCenter.y - halfHeight * scale;

                position = new Vector3(rootCenter.x, bottom + diameter * 0.5f * MeshKit.FruitSquash, rootCenter.z);
                return;
            }

            float bestVolume = -1f;
            foreach (Renderer r in originals)
            {
                Mesh mesh = null;
                MeshFilter filter = r.GetComponent<MeshFilter>();
                if (filter != null) mesh = filter.sharedMesh;
                SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
                if (skinned != null) mesh = skinned.sharedMesh;
                if (mesh == null) continue;

                Vector3 size = Vector3.Scale(mesh.bounds.size, r.transform.lossyScale) / rootScale;
                float volume = Mathf.Abs(size.x * size.y * size.z);
                if (volume <= bestVolume) continue;
                bestVolume = volume;

                Vector3 meshCenter = fruit.transform.InverseTransformPoint(r.transform.TransformPoint(mesh.bounds.center));
                diameter = Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * SizeFactor;
                position = new Vector3(meshCenter.x, meshCenter.y - size.y * 0.5f + diameter * 0.5f * MeshKit.FruitSquash, meshCenter.z);
            }

            if (diameter <= 0f)
                diameter = 0.3f;
        }
    }
}
