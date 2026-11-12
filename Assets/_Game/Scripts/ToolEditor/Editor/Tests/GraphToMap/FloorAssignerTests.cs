using System.Linq;
using HeroTower.Editor.GraphToMap;
using NUnit.Framework;

namespace HeroTower.Tests.GraphToMap
{
    public class FloorAssignerTests
    {
        private static GraphSpec Spec(string text)
        {
            var r = GraphSpecParser.Parse(text);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            return r.Spec;
        }

        [Test]
        public void Assign_Sample_StartZeroGoalTop()
        {
            var spec = Spec(GraphToMapSamples.Level81);
            var f = FloorAssigner.Assign(spec);
            Assert.IsTrue(f.Ok, string.Join("\n", f.Errors));
            Assert.AreEqual(3, f.FloorCount);
            Assert.AreEqual(0, f.Floor["S"]);
            Assert.AreEqual(2, f.Floor["BOSS"]);
            Assert.AreEqual(13, f.Floor.Count);
            foreach (var (a, b) in spec.Edges)
                Assert.LessOrEqual(System.Math.Abs(f.Floor[a] - f.Floor[b]), FloorAssigner.MaxStep, $"{a}-{b}");
        }

        [Test]
        public void Assign_AutoFloorCount()
        {
            Assert.AreEqual(2, FloorAssigner.Assign(Spec("level 1\nS start\nA enemy 1\nBOSS boss 2\nS-A A-BOSS")).FloorCount);
            Assert.AreEqual(3, FloorAssigner.Assign(Spec("level 1\nS start\nA enemy 1\nB enemy 2\nC enemy 3\nBOSS boss 4\nS-A A-B B-C C-BOSS")).FloorCount);
        }

        [Test]
        public void Assign_ForcedFloorRespected()
        {
            var f = FloorAssigner.Assign(Spec(GraphToMapSamples.Level81.Replace("E1      enemy    9", "E1 enemy 9 floor=2")));
            Assert.IsTrue(f.Ok, string.Join("\n", f.Errors));
            Assert.AreEqual(2, f.Floor["E1"]);
        }

        [Test]
        public void Assign_ForcedFloorOnStart_Error()
        {
            var f = FloorAssigner.Assign(Spec("level 1\nS start floor=1\nA enemy 1\nBOSS boss 2\nS-A A-BOSS"));
            Assert.IsFalse(f.Ok);
        }

        [Test]
        public void Assign_DirectStartGoalTooFarApart_Error()
        {
            var f = FloorAssigner.Assign(Spec("level 1\nfloors 4\nS start\nA enemy 1\nB enemy 2\nBOSS boss 3\nS-A A-B B-BOSS S-BOSS"));
            Assert.IsFalse(f.Ok);
            Assert.IsTrue(f.Errors[0].Contains("S") && f.Errors[0].Contains("BOSS"), f.Errors[0]);
        }

        [Test]
        public void Assign_WeakerEnemyAbove_Warns()
        {
            var f = FloorAssigner.Assign(Spec("level 1\nfloors 4\nS start\nE1 enemy 20 floor=1\nE2 enemy 10 floor=2\nBOSS boss 30\nS-E1 E1-E2 E2-BOSS"));
            Assert.IsTrue(f.Ok, string.Join("\n", f.Errors));
            Assert.IsTrue(f.Warnings.Any(w => w.Contains("E2") && w.Contains("E1")), string.Join(" | ", f.Warnings));
            Assert.AreEqual(1, f.Warnings.Count);
        }

        [Test]
        public void Assign_BuffBetweenEnemies_StillWarns()
        {
            var f = FloorAssigner.Assign(Spec("level 1\nfloors 4\nS start\nE1 enemy 20 floor=1\nB buff 5 floor=1\nE2 enemy 10 floor=2\nBOSS boss 30\nS-E1 E1-B B-E2 E2-BOSS"));
            Assert.IsTrue(f.Warnings.Any(w => w.Contains("E2") && w.Contains("E1")), string.Join(" | ", f.Warnings));
        }

        [Test]
        public void Assign_SameInputSameResult()
        {
            var a = FloorAssigner.Assign(Spec(GraphToMapSamples.Level81));
            var b = FloorAssigner.Assign(Spec(GraphToMapSamples.Level81));
            CollectionAssert.AreEquivalent(a.Floor, b.Floor);
        }
    }
}
