using UnityEngine;

namespace GhostTrail
{
    /// <summary>
    /// Pure rendering component for a single Ghost. Owns its MeshFilter, MeshRenderer, and private
    /// Mesh, knows how to capture a visual snapshot from the source character, and applies the
    /// current color/alpha.
    ///
    /// Intentionally contains NO timing logic (fade timer, tweening, returning to the pool, etc.).
    /// Those responsibilities belong to GhostInstance. GhostRenderer only answers "what should be
    /// rendered", not "how long should it be rendered" or "when should it disappear"
    /// (Single Responsibility Principle).
    /// </summary>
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

            // The Mesh is created exactly ONCE for the entire lifetime of this pooled Ghost.
            // A Ghost may be reused hundreds of times, but this Mesh is never destroyed and
            // recreated. Instead, its contents are simply overwritten on each spawn.
            //
            // MarkDynamic() informs the graphics driver that this Mesh will be updated frequently,
            // allowing Unity to choose a more appropriate buffer allocation strategy and reducing
            // the likelihood of GPU stalls during mesh uploads.
            ownedMesh = new Mesh { name = "GhostMesh (pooled)" };
            ownedMesh.MarkDynamic();
            meshFilter.sharedMesh = ownedMesh;

            meshRenderer.enabled = false;
        }

        /// <summary>
        /// Captures a snapshot by copying geometry from <paramref name="sourceMesh"/> and assigning
        /// the corresponding ghost material for each source material. Transform handling is NOT
        /// performed here—that is the responsibility of GhostInstance.
        /// </summary>
        public void ApplySnapshot(Mesh sourceMesh, Material[] sourceMaterials, Shader ghostShader)
        {
            GhostMeshSampler.CopyTo(sourceMesh, ownedMesh);

            EnsureMaterialArraySize(sourceMaterials.Length);
            for (int i = 0; i < sourceMaterials.Length; i++)
                ghostMaterials[i] = GhostMaterialProvider.GetOrCreate(sourceMaterials[i], ghostShader);

            meshRenderer.sharedMaterials = ghostMaterials;
        }

        /// <summary>
        /// Sets the color and alpha through MaterialPropertyBlock without creating new Material
        /// instances or breaking SRP Batcher compatibility.
        /// </summary>
        public void SetColor(Color color)
        {
            meshRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(ColorPropertyId, color);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        /// <summary>
        /// Disables the renderer when the Ghost returns to the pool (idle state). The Mesh is NOT
        /// destroyed and will be reused on the next spawn.
        /// </summary>
        public void Hide() => meshRenderer.enabled = false;

        public void Show() => meshRenderer.enabled = true;

        private void EnsureMaterialArraySize(int size)
        {
            // Reallocate the array only if the number of submeshes/materials changes (for example,
            // after switching to a skin with a different atlas page). This is a rare event, not
            // something that happens every spawn.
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