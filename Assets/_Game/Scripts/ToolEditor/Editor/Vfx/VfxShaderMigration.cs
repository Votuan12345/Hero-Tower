using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.ToolEditor.Vfx
{
    public enum VfxSourceShader
    {
        BlendCG,
        SwordSlash
    }

    public sealed class VfxMaterialSnapshot
    {
        readonly IReadOnlyDictionary<string, float> _floats;
        readonly IReadOnlyDictionary<string, Vector4> _vectors;
        readonly HashSet<string> _textures;

        public VfxMaterialSnapshot(IReadOnlyDictionary<string, float> floats, IReadOnlyDictionary<string, Vector4> vectors, IReadOnlyCollection<string> assignedTextures)
        {
            _floats = floats;
            _vectors = vectors;
            _textures = new HashSet<string>(assignedTextures);
        }

        public float GetFloat(string name, float fallback) => _floats.TryGetValue(name, out var v) ? v : fallback;
        public Vector4 GetVector(string name, Vector4 fallback) => _vectors.TryGetValue(name, out var v) ? v : fallback;
        public bool HasTexture(string name) => _textures.Contains(name);
    }

    public sealed class VfxMigrationResult
    {
        public string TargetShaderName { get; }
        public IReadOnlyList<string> Keywords { get; }
        public IReadOnlyList<string> Warnings { get; }
        public IReadOnlyDictionary<string, float> ToggleFloats { get; }

        public VfxMigrationResult(string targetShaderName, IReadOnlyList<string> keywords, IReadOnlyList<string> warnings, IReadOnlyDictionary<string, float> toggleFloats)
        {
            TargetShaderName = targetShaderName;
            Keywords = keywords;
            Warnings = warnings;
            ToggleFloats = toggleFloats;
        }
    }

    public static class VfxShaderMigration
    {
        public const string BlendShaderName = "HeroTower/VFX/Particle Blend";
        public const string SwordSlashShaderName = "HeroTower/VFX/Sword Slash";
        public const string SourceBlendCGGuid = "00191177e5fd5c4468ad546ce87ef329";
        public const string SourceSwordSlashGuid = "1c658274f9a314546be62e32eea23521";

        public static VfxMigrationResult Plan(VfxSourceShader source, VfxMaterialSnapshot snapshot)
        {
            return source == VfxSourceShader.BlendCG ? PlanBlend(snapshot) : PlanSwordSlash(snapshot);
        }

        static VfxMigrationResult PlanBlend(VfxMaterialSnapshot s)
        {
            bool noise = s.HasTexture("_Noise");
            bool flow = s.GetVector("_DistortionSpeedXYPowerZ", Vector4.zero).z != 0f;
            bool glow = s.GetFloat("_Usecenterglow", 0f) >= 0.5f;

            var keywords = new List<string>();
            if (noise) keywords.Add("_NOISE_ON");
            if (flow) keywords.Add("_FLOW_ON");
            if (glow) keywords.Add("_CENTERGLOW_ON");

            var warnings = new List<string>();
            if (s.GetFloat("_Use_fresnel", 0f) >= 0.5f) warnings.Add("_Use_fresnel");
            if (s.GetFloat("_Useonlycolor", 0f) >= 0.5f) warnings.Add("_Useonlycolor");

            var toggles = new Dictionary<string, float>
            {
                ["_UseNoise"] = noise ? 1f : 0f,
                ["_UseFlow"] = flow ? 1f : 0f,
                ["_Usecenterglow"] = glow ? 1f : 0f
            };
            return new VfxMigrationResult(BlendShaderName, keywords, warnings, toggles);
        }

        static VfxMigrationResult PlanSwordSlash(VfxMaterialSnapshot s)
        {
            bool flow = s.GetFloat("_Flowpower", 0f) != 0f;
            var keywords = new List<string>();
            if (flow) keywords.Add("_FLOW_ON");

            var toggles = new Dictionary<string, float> { ["_UseFlow"] = flow ? 1f : 0f };
            return new VfxMigrationResult(SwordSlashShaderName, keywords, new List<string>(), toggles);
        }
    }
}
