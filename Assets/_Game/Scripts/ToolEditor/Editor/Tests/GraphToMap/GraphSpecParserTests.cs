using System.Linq;
using HeroTower.Editor.GraphToMap;
using HeroTower.Editor.LevelGenerator;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class GraphSpecParserTests
    {
        private const string Mini = "level 5\nS start\nE1 enemy 3\nBOSS boss 9\nS-E1 E1-BOSS\n";

        private static void AssertError(string text, int line, string keyword)
        {
            var r = GraphSpecParser.Parse(text);
            Assert.IsFalse(r.Ok, "Phải có lỗi: " + keyword);
            Assert.IsTrue(r.Errors.Any(e => e.Contains(keyword) && (line <= 0 || e.Contains($"dòng {line}"))),
                $"Thiếu lỗi '{keyword}' dòng {line}. Có: {string.Join(" | ", r.Errors)}");
        }

        [Test]
        public void Parse_Sample_ReadsAllNodesAndEdges()
        {
            var r = GraphSpecParser.Parse(GraphToMapSamples.Level81);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(81, r.Spec.Level);
            Assert.AreEqual(1, r.Spec.Theme);
            Assert.AreEqual(100, r.Spec.StartPower);
            Assert.AreEqual(3, r.Spec.Floors);
            Assert.AreEqual(13, r.Spec.Nodes.Count);
            Assert.AreEqual(19, r.Spec.Edges.Count);
            Assert.AreEqual("S", r.Spec.Start.Label);
            Assert.AreEqual("BOSS", r.Spec.Goal.Label);
            var boss = r.Spec.Node("BOSS");
            Assert.AreEqual(GenEntityKind.Boss, boss.Kind);
            Assert.AreEqual(28, boss.Value);
            Assert.IsTrue(boss.Pinned);
            Assert.AreEqual(new Vector2(5, 4), boss.Diagram);
            Assert.AreEqual(GenEntityKind.BombTrap, r.Spec.Node("X1_2").Kind);
            Assert.AreEqual(4, r.Spec.Node("X1_2").Value);
            Assert.AreEqual(GenEntityKind.RewardRoom, r.Spec.Node("M1").Kind);
            Assert.AreEqual(GenEntityKind.Range, r.Spec.Node("X2_3").Kind);
            Assert.AreEqual(5, r.Spec.Neighbors("S").Count());
            Assert.IsNull(r.Spec.Enemy);
        }

        [Test]
        public void Parse_EnemyTheme()
        {
            var r = GraphSpecParser.Parse("enemy demon\n" + Mini);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(HeroTower.Shared.EnemyTheme.Demon, r.Spec.Enemy);
        }

        [Test]
        public void Parse_ForcedFloor()
        {
            var r = GraphSpecParser.Parse(Mini.Replace("E1 enemy 3", "E1 enemy 3 floor=1"));
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(1, r.Spec.Node("E1").ForcedFloor);
            Assert.IsNull(r.Spec.Node("BOSS").ForcedFloor);
        }

        [Test]
        public void Parse_ToleratesWhitespaceAndCrlf()
        {
            var text = GraphToMapSamples.Level81.Replace("\r\n", "\n").Replace("\n", "\r\n")
                .Replace("E1      enemy", "E1\tenemy\t") + "\r\n\r\n   \r\n# hết\r\n";
            var r = GraphSpecParser.Parse(text);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(13, r.Spec.Nodes.Count);
            Assert.AreEqual(19, r.Spec.Edges.Count);
        }

        [Test]
        public void Parse_KindIsCaseInsensitive()
        {
            var r = GraphSpecParser.Parse("level 5\nS START\nE1 ENEMY 3\nBOSS Boss 9\nS-E1 E1-BOSS\n");
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(GenEntityKind.Boss, r.Spec.Node("BOSS").Kind);
            Assert.AreEqual(GenEntityKind.Enemy, r.Spec.Node("E1").Kind);
        }

        [Test]
        public void Parse_DuplicateEdgeMergedSelfLoopError()
        {
            var r = GraphSpecParser.Parse(Mini + "S-E1 E1-S\n");
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(2, r.Spec.Edges.Count);
            Assert.AreEqual(2, r.Warnings.Count);
            AssertError(Mini + "S-S\n", 6, "tự nối");
        }

        [Test]
        public void Parse_Errors_ReportLine()
        {
            AssertError("level 5\nS start\nE1 enemy 3\nE1 enemy 4\nBOSS boss 9\nS-E1 E1-BOSS\n", 4, "trùng");
            AssertError(Mini + "X teleport\n", 6, "chưa hỗ trợ");
            AssertError(Mini + "X foo 3\n", 6, "loại");
            AssertError(Mini + "E1-ZZ\n", 6, "ZZ");
            AssertError(Mini + "S2 start\n", 6, "Start");
            AssertError("level 5\nS start\nE1 enemy 3\nS-E1\n", 0, "đích");
            AssertError(Mini + "A enemy 1\nB enemy 2\nA-B\n", 0, "liên thông");
            AssertError("level 5\nS start\nE1 enemy\nBOSS boss 9\nS-E1 E1-BOSS\n", 3, "số");
            AssertError("S start\nE1 enemy 3\nBOSS boss 9\nS-E1 E1-BOSS\n", 0, "level");
        }
    }
}
