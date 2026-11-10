using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.ToolEditor.Vfx.Tests
{
    public class VfxParityTests
    {
        const float Tolerance = VfxShaderMigrationWindow.Tolerance;
        const float MaxFractionOver = VfxShaderMigrationWindow.MaxFractionOver;
        const float MaxOutlier = VfxShaderMigrationWindow.MaxOutlier;
        const string Archer = "Assets/Hovl Studio/Archer skills pack/Materials/";
        const string HS = "Assets/Hovl Studio/HSFiles/Materials/";

        Mesh _quad;

        [SetUp]
        public void SetUp() => _quad = VfxParityRenderer.CreateTestQuad();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_quad);

        // Luôn dựng lại bằng shader Hovl gốc: sau khi migrate, asset đã trỏ sang shader mới.
        static Material Copy(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.IsNotNull(asset, path);
            string guid = path.Contains("SwordSlash") ? VfxShaderMigration.SourceSwordSlashGuid : VfxShaderMigration.SourceBlendCGGuid;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
            var material = new Material(shader);
            material.CopyPropertiesFromMaterial(asset);
            material.shaderKeywords = new[] { "_SURFACE_TYPE_TRANSPARENT" };
            return material;
        }

        void AssertParity(Material original)
        {
            var migrated = VfxParityRenderer.CreateMigratedCopy(original);
            var (a, b) = VfxParityRenderer.RenderPair(original, migrated, _quad);
            float diff = VfxParityRenderer.MaxChannelDiff(a, b);
            float over = VfxParityRenderer.FractionOver(a, b, Tolerance);
            float coverage = VfxParityRenderer.MaxChannel(a);
            if (diff > Tolerance || coverage <= 0.05f)
            {
                string dir = System.IO.Path.Combine("Temp", "VfxParity");
                System.IO.Directory.CreateDirectory(dir);
                string name = TestContext.CurrentContext.Test.Name;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + "_old.png"), a.EncodeToPNG());
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + "_new.png"), b.EncodeToPNG());
            }
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
            Object.DestroyImmediate(migrated);
            Object.DestroyImmediate(original);
            Assert.Greater(coverage, 0.05f, "original rendered nothing");
            Assert.LessOrEqual(over, MaxFractionOver, $"max diff {diff * 255f:0}/255");
            Assert.LessOrEqual(diff, MaxOutlier);
        }

        [Test]
        public void Parity_BlendCG_MainTexOnly_Alpha() => AssertParity(Copy(Archer + "Arrow10bcg.mat"));

        [Test]
        public void Parity_BlendCG_Additive() => AssertParity(Copy(Archer + "Flare21cg.mat"));

        [Test]
        public void Parity_BlendCG_NoiseNull_Speed()
        {
            // MainTex phải wrap Repeat: texture Clamp cuộn theo thời gian sẽ trôi ra ngoài và rỗng.
            var m = Copy(HS + "Trails73cg2.mat");
            m.SetTexture("_MainTex", m.GetTexture("_Noise"));
            m.SetTexture("_Noise", null);
            m.SetVector("_DistortionSpeedXYPowerZ", Vector4.zero);
            m.SetVector("_SpeedMainTexUVNoiseZW", new Vector4(0.3f, 0.1f, 0.2f, 0.4f));
            AssertParity(m);
        }

        [Test]
        public void Parity_BlendCG_Noise_Flow_Mask_CenterGlow()
        {
            var m = Copy(HS + "Trails73cg2.mat");
            m.SetVector("_DistortionSpeedXYPowerZ", new Vector4(0.2f, 0.1f, 0.4f, 0));
            m.SetFloat("_Usecenterglow", 1);
            AssertParity(m);
        }

        [Test]
        public void Parity_BlendCG_CenterGlow_Mask() => AssertParity(Copy(HS + "MagicCircle29bcg.mat"));

        [Test]
        public void Parity_BlendCG_TilingOffset()
        {
            var m = Copy(Archer + "Arrow10bcg.mat");
            m.SetTextureScale("_MainTex", new Vector2(1.5f, 1.5f));
            m.SetTextureOffset("_MainTex", new Vector2(-0.2f, -0.1f));
            AssertParity(m);
        }

        [Test]
        public void Parity_SwordSlash2() => AssertParity(Copy(HS + "SwordSlash2.mat"));

        [Test]
        public void Parity_SwordSlash_SmoothDissolve_Flow()
        {
            var m = Copy(HS + "SwordSlash2.mat");
            var noise = AssetDatabase.LoadAssetAtPath<Material>(HS + "Trails73cg2.mat").GetTexture("_Noise");
            m.SetTexture("_Flow", noise);
            m.SetFloat("_Usesmoothdissolve", 1);
            m.SetFloat("_Flowpower", 0.2f);
            m.SetVector("_SpeedFlow", new Vector4(0.3f, 0.2f, 0, 0));
            AssertParity(m);
        }

        [Test]
        public void MaxChannelDiff_DetectsDifference()
        {
            var a = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var b = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var black = new Color[4];
            a.SetPixels(black);
            black[3] = new Color(0.5f, 0, 0, 0);
            b.SetPixels(black);
            a.Apply();
            b.Apply();
            Assert.AreEqual(0.5f, VfxParityRenderer.MaxChannelDiff(a, b), 0.01f);
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }
    }
}
