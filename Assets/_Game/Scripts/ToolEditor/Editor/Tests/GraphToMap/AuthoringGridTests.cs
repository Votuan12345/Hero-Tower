using HeroTower.Editor.GraphToMap;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.GraphToMap
{
    public class AuthoringGridTests
    {
        private static GraphToMapConfigSO Config(int k = 2, int l = 2)
        {
            var cfg = ScriptableObject.CreateInstance<GraphToMapConfigSO>();
            cfg.mapScale = 5f;
            cfg.cellWidth = 1f;
            cfg.cellHeight = 0.5f;
            cfg.fineCellsPerCoarse = k;
            cfg.floorLiftCells = l;
            return cfg;
        }

        [Test]
        public void CellToWorld_MatchesAuthoringFormula()
        {
            Assert.AreEqual(new Vector3(2.5f, 1.25f, 0), AuthoringGrid.CellToWorld(new Vector2(1, 0), 5f));
            Assert.AreEqual(new Vector3(-2.5f, 1.25f, 0), AuthoringGrid.CellToWorld(new Vector2(0, 1), 5f));
            Assert.AreEqual(new Vector3(0, 5f, 0), AuthoringGrid.CellToWorld(new Vector2(2, 2), 5f));
        }

        [Test]
        public void SortingOrder_TopLeftFormula()
        {
            Assert.AreEqual(1000, AuthoringGrid.SortingOrder(new Vector2Int(0, 0), 0));
            Assert.AreEqual(1000 - 12, AuthoringGrid.SortingOrder(new Vector2Int(1, 0), 0));
            Assert.AreEqual(13000 - 8, AuthoringGrid.SortingOrder(new Vector2Int(0, 1), 2));
        }

        [Test]
        public void PlacementWorld_AddsVisualAndExtraTimesScale()
        {
            var block = ScriptableObject.CreateInstance<MapBlockDataSO>();
            block.visualOffset = new Vector2(0.2f, 0.1f);
            var basePos = AuthoringGrid.CellToWorld(new Vector2(1, 1), 5f);
            Assert.AreEqual(basePos, AuthoringGrid.PlacementWorld(block, new Vector2Int(1, 1), new Vector2(3, 3), 5f), "sprite null ⇒ đúng ô");

            var tex = new Texture2D(10, 20);
            block.sprite = Sprite.Create(tex, new Rect(0, 0, 10, 20), new Vector2(0.5f, 0.5f), 10);
            block.anchorOffset = new Vector2(0.5f, 0f);
            var p = AuthoringGrid.PlacementWorld(block, new Vector2Int(1, 1), new Vector2(0.1f, 0f), 5f);
            Assert.AreEqual(basePos.x + (0.2f + 0.1f) * 5f, p.x, 1e-4f);
            Assert.AreEqual(basePos.y + 0.5f * 2f * 5f + 0.1f * 5f, p.y, 1e-4f);
            Object.DestroyImmediate(block.sprite);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(block);
        }

        [Test]
        public void Config_DerivedSteps()
        {
            var cfg = Config();
            Assert.AreEqual(5f, cfg.PlateStepX, 1e-4f);
            Assert.AreEqual(2.5f, cfg.PlateStepY, 1e-4f);
            Assert.AreEqual(5f, cfg.FloorHeight, 1e-4f);
            Assert.AreEqual(2, cfg.FloorRows);
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void CellCenter_MatchesAuthoringGridOfLiftedAnchor()
        {
            var cfg = Config();
            Assert.AreEqual(new Vector2Int(10, 6), cfg.FineAnchor(new Vector2Int(3, 1), 2));
            var expected = AuthoringGrid.CellToWorld(new Vector2(10, 6), 5f);
            Assert.AreEqual(expected, cfg.CellCenter(new Vector2Int(3, 1), 2));
            var stairMid = AuthoringGrid.CellToWorld(new Vector2(6 + 1, 2 + 1), 5f);
            Assert.AreEqual(stairMid, cfg.CellCenter(new Vector2Int(3, 1), 0.5f));
            Object.DestroyImmediate(cfg);
        }
    }
}
