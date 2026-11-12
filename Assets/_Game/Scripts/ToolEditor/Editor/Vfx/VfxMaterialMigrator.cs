using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeroTower.ToolEditor.Vfx
{
    public static class VfxMaterialMigrator
    {
        public static bool TryGetSource(Material material, out VfxSourceShader source)
        {
            source = default;
            if (material == null || material.shader == null) return false;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(material.shader, out string guid, out long _)) return false;

            if (guid == VfxShaderMigration.SourceBlendCGGuid) { source = VfxSourceShader.BlendCG; return true; }
            if (guid == VfxShaderMigration.SourceSwordSlashGuid) { source = VfxSourceShader.SwordSlash; return true; }
            return false;
        }

        public static VfxMaterialSnapshot Snapshot(Material material)
        {
            var floats = new Dictionary<string, float>();
            var vectors = new Dictionary<string, Vector4>();
            var shader = material.shader;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                string name = shader.GetPropertyName(i);
                switch (shader.GetPropertyType(i))
                {
                    case ShaderPropertyType.Float:
                    case ShaderPropertyType.Range:
                        if (material.HasFloat(name)) floats[name] = material.GetFloat(name);
                        break;
                    case ShaderPropertyType.Vector:
                        if (material.HasVector(name)) vectors[name] = material.GetVector(name);
                        break;
                }
            }

            var textures = material.GetTexturePropertyNames().Where(n => material.GetTexture(n) != null).ToList();
            return new VfxMaterialSnapshot(floats, vectors, textures);
        }

        static readonly string[] UnsupportedKeywords = { "_ALPHAPREMULTIPLY_ON", "_ALPHAMODULATE_ON", "_ALPHATEST_ON" };

        public static VfxMigrationResult PlanFor(Material material)
        {
            if (!TryGetSource(material, out var source)) return null;

            var result = VfxShaderMigration.Plan(source, Snapshot(material));
            var unsupported = UnsupportedKeywords.Where(material.IsKeywordEnabled).ToList();
            if (unsupported.Count == 0) return result;

            var warnings = result.Warnings.Concat(unsupported).ToList();
            return new VfxMigrationResult(result.TargetShaderName, result.Keywords, warnings, result.ToggleFloats);
        }

        public static void Apply(Material material, VfxMigrationResult result)
        {
            material.shader = Shader.Find(result.TargetShaderName);
            foreach (var toggle in result.ToggleFloats)
                material.SetFloat(toggle.Key, toggle.Value);
            material.shaderKeywords = result.Keywords.ToArray();
        }
    }
}
