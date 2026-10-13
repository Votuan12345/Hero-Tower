using System.Collections.Generic;
using UnityEngine;

namespace GhostTrail
{
    public static class GhostMaterialProvider
    {
        private static readonly Dictionary<Material, Material> Cache = new Dictionary<Material, Material>();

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