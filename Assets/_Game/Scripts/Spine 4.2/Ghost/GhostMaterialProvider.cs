using System.Collections.Generic;
using UnityEngine;

namespace GhostTrail
{
    /// <summary>
    /// Caches materials used by Ghosts, maintaining a one-to-one mapping between each original
    /// character material and its corresponding ghost material.
    ///
    /// ==== WHY CACHE WITH A Dictionary INSTEAD OF `new Material(...)` EVERY SPAWN ====
    /// A Spine character typically uses only one or two materials (depending on atlas pages or
    /// blend modes), and that set does NOT change between dashes. Therefore, throughout the entire
    /// lifetime of the game, only that many ghost materials are ever needed. Each one is created
    /// exactly ONCE and then reused forever, resulting in zero allocations during gameplay after
    /// the initial warm-up (the first dash).
    ///
    /// Per-instance alpha is NOT written directly to the Material (doing so would break the SRP
    /// Batcher / GPU instancing because every ghost would require its own Material instance).
    /// Instead, alpha is applied through a MaterialPropertyBlock in GhostRenderer, allowing
    /// multiple Ghosts to share the SAME Material instance while still rendering with different
    /// alpha values.
    /// </summary>
    public static class GhostMaterialProvider
    {
        private static readonly Dictionary<Material, Material> Cache = new Dictionary<Material, Material>();

        /// <summary>
        /// Returns (or creates if necessary) the ghost material corresponding to an original
        /// character material.
        /// </summary>
        /// <param name="sourceMaterial">The original material currently used by the character.</param>
        /// <param name="ghostShader">
        /// Custom shader used by the ghost (e.g. "Spine/Special/SkeletonGhost" included in the
        /// Spine Examples, or a custom URP shader supporting Blend One OneMinusSrcAlpha for an
        /// additive trail). If null, the original material's shader is preserved. This is
        /// acceptable if the original shader already supports transparency through _Color.a,
        /// such as the default Spine/Skeleton shaders.
        /// </param>
        public static Material GetOrCreate(Material sourceMaterial, Shader ghostShader)
        {
            if (sourceMaterial == null) return null;

            if (Cache.TryGetValue(sourceMaterial, out Material cached) && cached != null)
                return cached;

            var ghostMaterial = new Material(sourceMaterial) { name = sourceMaterial.name + " (Ghost)" };
            if (ghostShader != null)
                ghostMaterial.shader = ghostShader;

            if (!ghostMaterial.HasProperty("_Color"))
            {
                Debug.LogWarning($"[GhostMaterialProvider] Shader '{ghostMaterial.shader.name}' " +
                                 "does not contain the '_Color' property. Alpha fading via " +
                                 "MaterialPropertyBlock will have no effect on this material.");
            }

            Cache[sourceMaterial] = ghostMaterial;
            return ghostMaterial;
        }

        /// <summary>
        /// Releases all cached materials. Call this when unloading a scene or completely switching
        /// to a different character.
        /// </summary>
        public static void ClearCache()
        {
            foreach (Material material in Cache.Values)
            {
                if (material != null)
                {
                    if (Application.isPlaying)
                        Object.Destroy(material);
                    else
                        Object.DestroyImmediate(material);
                }
            }
            Cache.Clear();
        }
    }
}