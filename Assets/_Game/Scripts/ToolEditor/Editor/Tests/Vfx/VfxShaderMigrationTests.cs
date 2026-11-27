using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.ToolEditor.Vfx.Tests
{
    public class VfxShaderMigrationTests
    {
        static VfxMaterialSnapshot Snap(Dictionary<string, float> f = null, Dictionary<string, Vector4> v = null, params string[] tex)
            => new VfxMaterialSnapshot(f ?? new Dictionary<string, float>(), v ?? new Dictionary<string, Vector4>(), tex);

        [Test]
        public void BlendCG_MainTexOnly_NoKeywords()
        {
            var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(tex: "_MainTex"));
            Assert.AreEqual("HeroTower/VFX/Particle Blend", r.TargetShaderName);
            CollectionAssert.IsEmpty(r.Keywords);
            CollectionAssert.IsEmpty(r.Warnings);
        }

        [Test]
        public void BlendCG_AllFeatures_AllKeywords()
        {
            var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
                new Dictionary<string, float> { ["_Usecenterglow"] = 1 },
                new Dictionary<string, Vector4> { ["_DistortionSpeedXYPowerZ"] = new Vector4(0.1f, 0, 0.3f, 0) },
                "_MainTex", "_Noise"));
            CollectionAssert.AreEquivalent(new[] { "_NOISE_ON", "_FLOW_ON", "_CENTERGLOW_ON" }, r.Keywords);
        }

        [Test]
        public void BlendCG_FlowTextureWithoutPower_FlowOff()
        {
            var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
                v: new Dictionary<string, Vector4> { ["_DistortionSpeedXYPowerZ"] = new Vector4(1, 1, 0, 0) },
                tex: new[] { "_MainTex", "_Flow" }));
            CollectionAssert.DoesNotContain(r.Keywords, "_FLOW_ON");
        }

        [Test]
        public void BlendCG_FlowPowerWithoutTexture_FlowOn()
        {
            var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
                v: new Dictionary<string, Vector4> { ["_DistortionSpeedXYPowerZ"] = new Vector4(0, 0, 0.5f, 0) },
                tex: "_MainTex"));
            CollectionAssert.Contains(r.Keywords, "_FLOW_ON");
        }

        [Test]
        public void BlendCG_FresnelAndOnlyColor_Warn()
        {
            var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
                new Dictionary<string, float> { ["_Use_fresnel"] = 1, ["_Useonlycolor"] = 1 }, tex: "_MainTex"));
            CollectionAssert.AreEquivalent(new[] { "_Use_fresnel", "_Useonlycolor" }, r.Warnings);
        }

        [Test]
        public void SwordSlash_FlowPowerZero_NoKeywords()
        {
            var r = VfxShaderMigration.Plan(VfxSourceShader.SwordSlash, Snap(
                new Dictionary<string, float> { ["_Flowpower"] = 0, ["_Desaturation"] = 0.8f }));
            Assert.AreEqual("HeroTower/VFX/Sword Slash", r.TargetShaderName);
            CollectionAssert.IsEmpty(r.Keywords);
        }

        [Test]
        public void SwordSlash_FlowPower_FlowOn()
        {
            var r = VfxShaderMigration.Plan(VfxSourceShader.SwordSlash, Snap(
                new Dictionary<string, float> { ["_Flowpower"] = 0.2f }));
            CollectionAssert.Contains(r.Keywords, "_FLOW_ON");
        }

        [Test]
        public void ToggleFloats_MatchKeywords()
        {
            var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
                new Dictionary<string, float> { ["_Usecenterglow"] = 1 }, tex: new[] { "_MainTex", "_Noise" }));
            Assert.AreEqual(1f, r.ToggleFloats["_UseNoise"]);
            Assert.AreEqual(0f, r.ToggleFloats["_UseFlow"]);
            Assert.AreEqual(1f, r.ToggleFloats["_Usecenterglow"]);
        }
    }
}
