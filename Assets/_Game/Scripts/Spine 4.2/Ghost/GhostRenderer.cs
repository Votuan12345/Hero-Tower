using UnityEngine;

namespace GhostTrail
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GhostRenderer : MonoBehaviour
    {
        private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");

        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private Mesh ownedMesh;
        private MaterialPropertyBlock propertyBlock;
        private Material[] ghostMaterials = System.Array.Empty<Material>();

        private void Awake()
        {
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            propertyBlock = new MaterialPropertyBlock();

            ownedMesh = new Mesh { name = "GhostMesh (pooled)" };
            ownedMesh.MarkDynamic();
            meshFilter.sharedMesh = ownedMesh;

            meshRenderer.enabled = false;
        }

        public void ApplySnapshot(Mesh sourceMesh, Material[] sourceMaterials, Shader ghostShader)
        {
            GhostMeshSampler.CopyTo(sourceMesh, ownedMesh);

            EnsureMaterialArraySize(sourceMaterials.Length);
            for (int i = 0; i < sourceMaterials.Length; i++)
                ghostMaterials[i] = GhostMaterialProvider.GetOrCreate(sourceMaterials[i], ghostShader);

            meshRenderer.sharedMaterials = ghostMaterials;
        }

        public void SetColor(Color color)
        {
            meshRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(ColorPropertyId, color);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        public void Hide() => meshRenderer.enabled = false;

        public void Show() => meshRenderer.enabled = true;

        private void EnsureMaterialArraySize(int size)
        {
            if (ghostMaterials.Length != size)
                ghostMaterials = new Material[size];
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
                Destroy(ownedMesh);
            else
                DestroyImmediate(ownedMesh);
        }
    }
}