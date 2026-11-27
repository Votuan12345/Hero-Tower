using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.LevelAuthoring
{
    public class TerrainLineDragTests
    {
        private static readonly Vector2 One = Vector2.one;
        private static readonly Vector2 Three = new(3, 3);

        private static List<Vector2Int> C((LineAxis axis, List<LineStep> steps) r) => r.steps.Select(x => x.cell).ToList();

        [Test]
        public void AxisX_WhenDxLarger()
        {
            var r = TerrainLineDrag.Steps(Vector2Int.zero, new Vector2Int(7, 2), Three, false);
            Assert.AreEqual(LineAxis.X, r.axis);
            CollectionAssert.AreEqual(new[] { new Vector2Int(3, 0), new Vector2Int(6, 0) }, C(r));
        }

        [Test]
        public void AxisY_Negative()
        {
            var r = TerrainLineDrag.Steps(new Vector2Int(2, 2), new Vector2Int(2, -5), Three, false);
            Assert.AreEqual(LineAxis.Y, r.axis);
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, -1), new Vector2Int(2, -4) }, C(r));
        }

        [Test]
        public void Tie_PicksX() =>
            Assert.AreEqual(LineAxis.X, TerrainLineDrag.Steps(Vector2Int.zero, new Vector2Int(2, 2), One, false).axis);

        [Test]
        public void Shorter_WhenDraggedBack() =>
            Assert.AreEqual(1, TerrainLineDrag.Steps(Vector2Int.zero, new Vector2Int(4, 0), Three, false).steps.Count);

        [Test]
        public void BelowStep_RealStartEmpty_VirtualStartOne()
        {
            Assert.AreEqual(0, TerrainLineDrag.Steps(Vector2Int.zero, new Vector2Int(2, 0), Three, false).steps.Count);
            CollectionAssert.AreEqual(new[] { Vector2Int.zero }, C(TerrainLineDrag.Steps(Vector2Int.zero, new Vector2Int(2, 0), Three, true)));
        }

        [Test]
        public void StepBelowOne_TreatedAsOne() =>
            Assert.AreEqual(3, TerrainLineDrag.Steps(Vector2Int.zero, new Vector2Int(3, 0), new Vector2(0.4f, -2f), false).steps.Count);

        [Test]
        public void FractionalStep_RoundsCellKeepsRemainder()
        {
            var r = TerrainLineDrag.Steps(Vector2Int.zero, new Vector2Int(8, 0), new Vector2(2.5f, 2.5f), false);
            CollectionAssert.AreEqual(new[] { new Vector2Int(3, 0), new Vector2Int(5, 0), new Vector2Int(8, 0) }, C(r));
            Assert.That(r.steps[0].remainder.x, Is.EqualTo(-0.5f).Within(1e-4));
            Assert.That(r.steps[1].remainder.x, Is.EqualTo(0f).Within(1e-4));
            Assert.That(r.steps[2].remainder.x, Is.EqualTo(-0.5f).Within(1e-4));
            Assert.IsTrue(r.steps.All(s => Mathf.Abs(s.remainder.y) < 1e-4));
        }

        [Test]
        public void FractionalStep_AxisY_RemainderOnY()
        {
            var r = TerrainLineDrag.Steps(Vector2Int.zero, new Vector2Int(0, 3), new Vector2(2.5f, 2.5f), false);
            Assert.AreEqual(new Vector2Int(0, 3), r.steps.Single().cell);
            Assert.That(r.steps[0].remainder.y, Is.EqualTo(-0.5f).Within(1e-4));
        }

        [Test]
        public void CellDeltaToWorld_IsoFormula()
        {
            Assert.AreEqual(new Vector3(2.5f, 1.25f, 0), TerrainLineDrag.CellDeltaToWorld(new Vector2(1, 0), 5f, 2.5f));
            Assert.AreEqual(new Vector3(-2.5f, 1.25f, 0), TerrainLineDrag.CellDeltaToWorld(new Vector2(0, 1), 5f, 2.5f));
        }

        [Test]
        public void Sorting_KeepsManualDelta()
        {
            int d = TerrainLineDrag.ManualDelta(1050, 1000);
            Assert.AreEqual(50, d);
            Assert.AreEqual(1170, TerrainLineDrag.SortingFor(1120, d));
        }

        [Test]
        public void ExtraOffset_DividesByScale()
        {
            var o = TerrainLineDrag.ExtraOffset(new Vector3(11, 4, 0), new Vector3(10, 4.5f, 0), 5f);
            Assert.That(o.x, Is.EqualTo(0.2f).Within(1e-4));
            Assert.That(o.y, Is.EqualTo(-0.1f).Within(1e-4));
        }

        [Test]
        public void NewBlockData_DefaultStepOne()
        {
            var b = ScriptableObject.CreateInstance<MapBlockDataSO>();
            Assert.AreEqual(Vector2.one, b.dragStepCells);
            Object.DestroyImmediate(b);
        }

        [Test]
        public void SuggestStep_RoundsToTenth()
        {
            Assert.That(TerrainLineDrag.SuggestStep(3.1f, 1f, EdgeType.Center), Is.EqualTo(3.1f).Within(1e-4));
            Assert.That(TerrainLineDrag.SuggestStep(1.1f, 1f, EdgeType.LeftEdge), Is.EqualTo(2.2f).Within(1e-4));
            Assert.That(TerrainLineDrag.SuggestStep(0.2f, 1f, EdgeType.Center), Is.EqualTo(1f).Within(1e-4));
        }
    }
}
