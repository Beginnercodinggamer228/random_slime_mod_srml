using UnityEngine;

namespace RndSlimeMod.Content
{
    internal class DifrutVisual : MonoBehaviour
    {
        public Mesh FreshMesh;
        public Mesh DriedMesh;
        public Material[] FreshMaterials;
        public Material[] DriedMaterials;

        private bool dried;

        public void ShowDried()
        {
            if (dried)
                return;
            dried = true;
            Apply(DriedMesh, DriedMaterials);
        }

        private void OnEnable()
        {
            Apply(dried ? DriedMesh : FreshMesh, dried ? DriedMaterials : FreshMaterials);
        }

        private void Apply(Mesh mesh, Material[] materials)
        {
            MeshFilter filter = GetComponent<MeshFilter>();
            MeshRenderer render = GetComponent<MeshRenderer>();
            if (filter == null || render == null || mesh == null)
                return;
            filter.sharedMesh = mesh;
            render.sharedMaterials = materials;
        }
    }
}
