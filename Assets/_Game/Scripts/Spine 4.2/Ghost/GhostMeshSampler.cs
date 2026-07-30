using System.Collections.Generic;
using UnityEngine;

namespace GhostTrail
{
    /// <summary>
    /// SOLE responsibility: copy geometry data (vertices/uv/colors/triangles) from a source Mesh
    /// (already baked by Spine for the current frame) into a destination Mesh owned by the Ghost.
    ///
    /// ==== WHY NOT COPY Skeleton/Bone/Slot ====
    /// spine-csharp 4.2 (Skeleton.cs) already provides a copy constructor:
    /// `new Skeleton(Skeleton skeleton)`, which deep-copies all Bone[]/Slot[]/drawOrder.
    /// This IS a valid way to create an independent animated skeleton (useful when a Ghost needs
    /// to continue playing its own animation or run separate logic).
    /// However, for this system the Ghost ONLY displays a static pose, does not play animation,
    /// and has no runtime logic, so using the copy constructor would:
    ///   - Allocate dozens of new Bone/Slot objects (GC) every time a ghost is spawned.
    ///   - Still require rebuilding the Mesh through a MeshGenerator to render that copied
    ///     Skeleton, costing roughly the same CPU work that the original SkeletonRenderer
    ///     has already performed, effectively doing the work TWICE for no benefit.
    /// The original SkeletonRenderer already computes all bone world transforms, applies
    /// attachments/deforms/skins/slot colors, and writes the final result directly into the Mesh
    /// every frame (LateUpdate). For a Ghost, the only thing we need is that already-baked pose.
    /// Copying the Mesh directly is much cheaper than rebuilding it from a Skeleton, and the Ghost
    /// never needs to know anything about Bones or Slots.
    ///
    /// ==== WARNING: DOUBLE-BUFFERED MESH ====
    /// SkeletonRenderer 4.2 uses `MeshRendererBuffers.GetNextMesh()` (double-buffering) to avoid GPU
    /// synchronization stalls while overwriting the Mesh every frame. This means only two Mesh
    /// objects are continuously reused in alternation. For example, Esoteric's original
    /// SkeletonGhost keeps a direct reference to `meshFilter.sharedMesh` without copying its data.
    /// After only ~2 frames, that Mesh will be overwritten with the character's new pose, causing
    /// a Ghost that is still fading out to suddenly change shape. Therefore, every Ghost MUST own
    /// its own Mesh and copy the baked geometry immediately when spawned. That is the sole purpose
    /// of this class.
    /// </summary>
    public static class GhostMeshSampler
    {
        // Shared buffers reused across ALL calls to avoid allocating new Lists every time a ghost
        // is spawned. Safe because Unity runs on a single thread, and the entire spawn pipeline
        // executes sequentially on the main thread with only one CopyTo() call active at a time
        // (no nested or concurrent calls).
        private static readonly List<Vector3> VertexBuffer = new List<Vector3>(256);
        private static readonly List<Vector2> UvBuffer = new List<Vector2>(256);
        private static readonly List<Color32> ColorBuffer = new List<Color32>(256);
        private static readonly List<int> TriangleBuffer = new List<int>(512);
        //private static readonly List<Vector3> NormalBuffer = new(256); // URP/Lit
        //private static readonly List<Vector4> TangentBuffer = new(256); // URP/Lit
        
        /// <summary>
        /// Copies vertices/uv/colors/triangles (for each submesh) from <paramref name="source"/>
        /// to <paramref name="destination"/> without allocating new C# arrays by reusing shared
        /// Lists together with Unity's non-alloc Mesh APIs
        /// (GetVertices/GetUVs/GetColors/GetTriangles/SetVertices/...).
        /// </summary>
        public static void CopyTo(Mesh source, Mesh destination)
        {
            if (source == null || destination == null) return;
            
            destination.Clear();

            source.GetVertices(VertexBuffer);
            source.GetUVs(0, UvBuffer);
            source.GetColors(ColorBuffer);
            //source.GetNormals(NormalBuffer); // URP/Lit
            //source.GetTangents(TangentBuffer); // URP/Lit
            
            destination.SetVertices(VertexBuffer);
            destination.SetUVs(0, UvBuffer);
            destination.SetColors(ColorBuffer);
            //destination.SetNormals(NormalBuffer); // URP/Lit
            //destination.SetTangents(TangentBuffer); // URP/Lit

            int subMeshCount = source.subMeshCount;
            destination.subMeshCount = subMeshCount;

            for (int i = 0; i < subMeshCount; i++)
            {
                source.GetTriangles(TriangleBuffer, i);
                destination.SetTriangles(TriangleBuffer, i);
            }
            
            destination.RecalculateBounds();
        }
    }
}