using HeroTower.Editor.LevelGenerator;
using NUnit.Framework;
using UnityEngine;
using Gen = HeroTower.Editor.LevelGenerator.LevelGenerator;

namespace HeroTower.Tests.LevelGenerator
{
    public class LevelGeneratorWindowTests
    {
        [Test]
        public void SetVariants_DiscardsPrevious()
        {
            var cfg = LevelGeneratorConfigSO.LoadDefault();
            var window = ScriptableObject.CreateInstance<LevelGeneratorWindow>();
            try
            {
                var a = Gen.Generate(new GenRequest { LevelNumber = 81, NodeCount = 10, Seed = 1, Variants = 1 }, cfg);
                var b = Gen.Generate(new GenRequest { LevelNumber = 81, NodeCount = 10, Seed = 2, Variants = 1 }, cfg);
                window.SetVariants(a);
                window.SetVariants(b);

                Assert.IsTrue(a[0].Assets.Config == null);
                Assert.IsTrue(b[0].Assets.Config != null);
            }
            finally
            {
                Object.DestroyImmediate(window);
            }
        }
    }
}
