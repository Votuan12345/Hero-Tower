using HeroTower.Editor.GraphToMap;
using NUnit.Framework;
using UnityEditor;

namespace HeroTower.Tests.GraphToMap
{
    public class GraphToMapWindowTests
    {
        [Test]
        public void PreviewSummary_Sample()
        {
            var r = GraphToMapPipeline.Run(GraphToMapSamples.Level81, new GraphToMapOptions { Seed = 1 }, GraphToMapConfigSO.LoadDefault());
            string s = GraphToMapWindow.PreviewSummary(r);
            StringAssert.Contains("13 node", s);
            StringAssert.Contains("3 tầng", s);
        }

        [Test]
        public void ApplyForm_OverridesKeyLines()
        {
            string text = GraphToMapWindow.ApplyForm(GraphToMapSamples.Level81, level: 95, theme: 2, startPower: 0);
            var r = GraphSpecParser.Parse(text);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Errors));
            Assert.AreEqual(95, r.Spec.Level);
            Assert.AreEqual(2, r.Spec.Theme);
            Assert.AreEqual(100, r.Spec.StartPower);
        }

        [Test]
        public void FormKey_ChangesWhenTextOrFormChanges()
        {
            string a = GraphToMapWindow.FormKey("level 81", 0, 0, 0, 0, 1, true);
            Assert.AreEqual(a, GraphToMapWindow.FormKey("level 81", 0, 0, 0, 0, 1, true));
            Assert.AreNotEqual(a, GraphToMapWindow.FormKey("level 82", 0, 0, 0, 0, 1, true));
            Assert.AreNotEqual(a, GraphToMapWindow.FormKey("level 81", 90, 0, 0, 0, 1, true));
            Assert.AreNotEqual(a, GraphToMapWindow.FormKey("level 81", 0, 0, 0, 0, 2, true));
        }

        [Test]
        public void FormKey_ChangesWithKitAndToggles()
        {
            string a = GraphToMapWindow.FormKey("t", 0, 0, 0, 0, 1, true, "kitA", true, true);
            Assert.AreNotEqual(a, GraphToMapWindow.FormKey("t", 0, 0, 0, 0, 1, true, "kitB", true, true));
            Assert.AreNotEqual(a, GraphToMapWindow.FormKey("t", 0, 0, 0, 0, 1, true, "kitA", false, true));
            Assert.AreNotEqual(a, GraphToMapWindow.FormKey("t", 0, 0, 0, 0, 1, true, "kitA", true, false));
        }

        [Test]
        public void PreviewSummary_WithKit_CountsBlocks()
        {
            var kit = AssetDatabase.LoadAssetAtPath<TerrainKitSO>(TerrainKitSO.Level20Path);
            var r = GraphToMapPipeline.Run(GraphToMapSamples.Level81, new GraphToMapOptions { Seed = 1, Kit = kit }, GraphToMapConfigSO.LoadDefault());
            StringAssert.Contains($"{r.Blocks.Blocks.Count} khối", GraphToMapWindow.PreviewSummary(r));
        }

        [Test]
        public void Open_DoesNotThrow()
        {
            var w = EditorWindow.GetWindow<GraphToMapWindow>();
            try
            {
                Assert.IsNotNull(w);
            }
            finally
            {
                w.Close();
            }
        }
    }
}
