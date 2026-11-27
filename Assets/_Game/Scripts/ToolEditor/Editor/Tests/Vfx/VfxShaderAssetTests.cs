using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.ToolEditor.Vfx.Tests
{
    public class VfxShaderAssetTests
    {
        const string BlendName = "HeroTower/VFX/Particle Blend";

        static Shader Blend => Shader.Find(BlendName);

        [Test]
        public void ParticleBlend_Compiles()
        {
            Assert.IsNotNull(Blend);
            Assert.IsFalse(ShaderUtil.ShaderHasError(Blend));
        }

        [TestCase("_MainTex")]
        [TestCase("_Noise")]
        [TestCase("_Flow")]
        [TestCase("_Mask")]
        [TestCase("_SpeedMainTexUVNoiseZW")]
        [TestCase("_DistortionSpeedXYPowerZ")]
        [TestCase("_Emission")]
        [TestCase("_Opacity")]
        [TestCase("_Usecenterglow")]
        public void ParticleBlend_HasProperty(string name)
        {
            Assert.GreaterOrEqual(Blend.FindPropertyIndex(name), 0);
        }

        [TestCase("_SrcBlend", 1f)]
        [TestCase("_DstBlend", 0f)]
        [TestCase("_SrcBlendAlpha", 1f)]
        [TestCase("_DstBlendAlpha", 0f)]
        [TestCase("_ZWrite", 0f)]
        [TestCase("_ZTest", 4f)]
        [TestCase("_Cull", 0f)]
        [TestCase("_Emission", 1f)]
        [TestCase("_Opacity", 1f)]
        public void ParticleBlend_DefaultFloat(string name, float expected)
        {
            Assert.AreEqual(expected, Blend.GetPropertyDefaultFloatValue(Blend.FindPropertyIndex(name)));
        }

        const string SlashName = "HeroTower/VFX/Sword Slash";

        static Shader Slash => Shader.Find(SlashName);

        [Test]
        public void SwordSlash_Compiles()
        {
            Assert.IsNotNull(Slash);
            Assert.IsFalse(ShaderUtil.ShaderHasError(Slash));
        }

        [TestCase("_MainTexture")]
        [TestCase("_EmissionTex")]
        [TestCase("_Dissolve")]
        [TestCase("_Flow")]
        [TestCase("_SpeedMainTexUVNoiseZW")]
        [TestCase("_SpeedFlow")]
        [TestCase("_Flowpower")]
        [TestCase("_Emission")]
        [TestCase("_Opacity")]
        [TestCase("_AddColor")]
        [TestCase("_Remap")]
        [TestCase("_Desaturation")]
        [TestCase("_Usesmoothdissolve")]
        public void SwordSlash_HasProperty(string name)
        {
            Assert.GreaterOrEqual(Slash.FindPropertyIndex(name), 0);
        }

        [TestCase("_Opacity", 1f)]
        [TestCase("_Emission", 1f)]
        [TestCase("_Desaturation", 0f)]
        [TestCase("_Flowpower", 0f)]
        public void SwordSlash_DefaultFloat(string name, float expected)
        {
            Assert.AreEqual(expected, Slash.GetPropertyDefaultFloatValue(Slash.FindPropertyIndex(name)));
        }

        [Test]
        public void SwordSlash_DefaultRemap()
        {
            Assert.AreEqual(new Vector4(-2, 1, 0, 0), Slash.GetPropertyDefaultVectorValue(Slash.FindPropertyIndex("_Remap")));
        }
    }
}
