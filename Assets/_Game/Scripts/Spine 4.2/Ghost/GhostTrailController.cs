using Spine.Unity;
using UnityEngine;

namespace GhostTrail
{
    /// <summary>
    /// The "conductor" of the system: attached to the character, tracks elapsed time using a float
    /// accumulator in Update (NO Coroutine) and decides when to spawn the next ghost. It does not
    /// render anything itself and does not manage object pooling details. Its only job is to
    /// coordinate the GhostPool and read snapshot data from the character's SkeletonRenderer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GhostTrailController : MonoBehaviour
    {
        [Header("Nguồn dữ liệu")]
        [Tooltip("The character's SkeletonRenderer (or SkeletonAnimation) used as the afterimage source.")]
        [SerializeField] private SkeletonRenderer sourceSkeleton;

        [Tooltip("MeshFilter on the same GameObject as the source Skeleton, used to read the baked " +
                 "mesh each frame. If left empty, it will be automatically assigned via GetComponent " +
                 "during Awake.")]
        [SerializeField] private MeshFilter sourceMeshFilter;

        [Tooltip("MeshRenderer on the same GameObject as the source Skeleton, used to read the " +
                 "current materials. If left empty, it will be automatically assigned via " +
                 "GetComponent during Awake.")]
        [SerializeField] private MeshRenderer sourceMeshRenderer;

        [Header("Prefab & Pool")]
        [Tooltip("Prefab containing GhostInstance + GhostRenderer (along with its MeshFilter/" +
                 "MeshRenderer). It MUST NOT contain any Collider, Rigidbody, gameplay component, " +
                 "or input-related component.")]
        [SerializeField] private GhostInstance ghostPrefab;

        [Tooltip("Parent Transform containing all prewarmed ghosts. This is only for keeping the " +
                 "Hierarchy organized and does not affect world transforms, since each ghost is " +
                 "always repositioned in world space when spawned.")]
        [SerializeField] private Transform poolParent;

        [Tooltip("Custom shader used by ghosts, for example " +
                 "'Spine/Special/SkeletonGhost' (included in Spine Examples) or a custom URP " +
                 "shader. Leave empty to keep the original shader.")]
        [SerializeField] private Shader ghostShader;

        [Header("Effect Settings")]
        [SerializeField] private GhostTrailSettings settings = new GhostTrailSettings();

        private GhostPool pool;
        private Material[] cachedSourceMaterials;
        private float spawnTimer;
        private bool isEmitting;

        public bool IsEmitting => isEmitting;

        private void Awake()
        {
            if (sourceMeshFilter == null) sourceMeshFilter = sourceSkeleton.GetComponent<MeshFilter>();
            if (sourceMeshRenderer == null) sourceMeshRenderer = sourceSkeleton.GetComponent<MeshRenderer>();

            pool = new GhostPool(ghostPrefab, poolParent, capacity: settings.MaxGhosts);

            RefreshSourceMaterials();
        }

        private void OnValidate()
        {
            settings?.Validate();
        }

        /// <summary>
        /// Refreshes and caches the character's current material array. Renderer.sharedMaterials
        /// ALWAYS allocates a new array every time it is accessed (Unity's default behavior). If
        /// called every time a ghost is spawned, it would generate continuous GC allocations during
        /// a dash. Since a character's materials usually change only when switching skins or outfits
        /// (a rare event, not every frame), we cache them once during Awake and call this method
        /// again only when a skin/material change occurs.
        /// </summary>
        public void RefreshSourceMaterials()
        {
            cachedSourceMaterials = sourceMeshRenderer.sharedMaterials;
        }

        /// <summary>Starts emitting afterimages (called when a dash begins).</summary>
        public void StartTrail()
        {
            isEmitting = true;
            spawnTimer = settings.SpawnInterval; // Spawn the first ghost immediately on the next frame.
        }

        /// <summary>Stops emitting afterimages (called when a dash ends).</summary>
        public void StopTrail()
        {
            isEmitting = false;
        }

        private void Update()
        {
            if (!isEmitting) return;

            spawnTimer += Time.deltaTime;
            if (spawnTimer < settings.SpawnInterval) return;
            
            spawnTimer -= settings.SpawnInterval;
            SpawnGhost();
        }
        
        public void SpawnGhost()
        {
            Mesh mesh = sourceMeshFilter.sharedMesh;
            if (mesh == null || mesh.vertexCount == 0) return;

            GhostInstance ghost = pool.AcquireNext(out int slot);
            ghost.Spawn(
                source: sourceSkeleton.transform,
                sourceMesh: mesh,
                sourceMaterials: cachedSourceMaterials,
                ghostShader: ghostShader,
                settings: settings,
                ownerPool: pool,
                slotIndex: slot);
        }
    }
}