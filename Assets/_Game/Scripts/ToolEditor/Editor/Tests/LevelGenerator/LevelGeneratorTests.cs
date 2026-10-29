using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.LevelGenerator;
using NUnit.Framework;
using Gen = HeroTower.Editor.LevelGenerator.LevelGenerator;

namespace HeroTower.Tests.LevelGenerator
{
    public class LevelGeneratorTests
    {
        private readonly List<GenVariant> _made = new();
        private LevelGeneratorConfigSO Cfg => LevelGeneratorConfigSO.LoadDefault();

        [TearDown]
        public void TearDown()
        {
            Gen.Discard(_made);
            _made.Clear();
        }

        private List<GenVariant> Run(GenRequest request)
        {
            var list = Gen.Generate(request, Cfg);
            _made.AddRange(list);
            return list;
        }

        [Test]
        public void Generate_ReturnsRequestedVariants()
        {
            var list = Run(new GenRequest { LevelNumber = 81, Seed = 10, Variants = 3 });
            Assert.AreEqual(3, list.Count);
            CollectionAssert.AreEqual(new[] { 10, 11, 12 }, list.Select(v => v.Seed));
        }

        [Test]
        public void Generate_PassedImpliesBaselineAndBand()
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                foreach (var v in Run(new GenRequest { LevelNumber = 81, NodeCount = 18, Seed = seed, Variants = 1 }))
                {
                    if (v.Passed)
                    {
                        Assert.AreEqual(1f, v.Score.WinSensible);
                        Assert.That(v.Score.Score, Is.InRange(40, 49));
                    }
                    else
                    {
                        Assert.IsNotEmpty(v.Reasons);
                    }
                }
            }
        }

        // Review #4: Start Power 1 không thể có mồi < Power vào → báo rõ, không để "Baseline thắng 0%".
        [Test]
        public void Generate_StartPowerOne_ReportsClearReason()
        {
            var v = Run(new GenRequest { LevelNumber = 81, NodeCount = 12, StartPower = 1, Seed = 1, Variants = 1 })[0];
            Assert.IsFalse(v.Passed);
            StringAssert.Contains("Start Power", string.Join(";", v.Reasons));
        }

        [Test]
        public void Generate_SameSeedSameNumbers()
        {
            var request = new GenRequest { LevelNumber = 81, NodeCount = 16, Seed = 4, Variants = 1 };
            var a = Run(request)[0];
            var b = Run(request)[0];
            foreach (var node in a.Map.Nodes.Values)
                Assert.AreEqual(node.Value, b.Map.Nodes[node.Id].Value, node.Id);
        }

        // Test hiệu chỉnh: đỏ thì chỉnh luật Refine / knob, không nới test.
        [Test]
        public void Generate_AtLeastOnePassPerDifficulty()
        {
            foreach (GenDifficulty d in Enum.GetValues(typeof(GenDifficulty)))
            {
                var list = Run(new GenRequest { LevelNumber = 81, NodeCount = 18, Shape = GenShape.Medium, Difficulty = d, Seed = 1, Variants = 8 });
                Assert.IsTrue(list.Any(v => v.Passed),
                    $"{d}: " + string.Join(" | ", list.Select(v => $"seed {v.Seed}: {(v.Score != null ? v.Score.Score : -1)} {string.Join(",", v.Reasons)}")));
            }
        }
    }
}
