using HeroTower.Player;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class AttackMotionMathTests
    {
        [Test]
        public void ToTargetX_TargetRight_StopsBeforeTarget() =>
            Assert.AreEqual(8.5f, AttackMotionMath.ToTargetX(0f, 10f, 1.5f), 1e-4f);

        [Test]
        public void ToTargetX_TargetLeft_StopsBeforeTarget() =>
            Assert.AreEqual(-8.5f, AttackMotionMath.ToTargetX(0f, -10f, 1.5f), 1e-4f);

        [Test]
        public void ToTargetX_TargetCloserThanStop_StaysAtOrigin() =>
            Assert.AreEqual(2f, AttackMotionMath.ToTargetX(2f, 3f, 1.5f), 1e-4f);

        [Test]
        public void ToTargetX_NegativeStop_TreatedAsZero() =>
            Assert.AreEqual(10f, AttackMotionMath.ToTargetX(0f, 10f, -1f), 1e-4f);

        [Test]
        public void ArcOffset_ZeroAtEndsPeakAtMiddle()
        {
            Assert.AreEqual(0f, AttackMotionMath.ArcOffset(0f, 2f), 1e-4f);
            Assert.AreEqual(0f, AttackMotionMath.ArcOffset(1f, 2f), 1e-4f);
            Assert.AreEqual(2f, AttackMotionMath.ArcOffset(0.5f, 2f), 1e-4f);
            Assert.AreEqual(0f, AttackMotionMath.ArcOffset(1.5f, 2f), 1e-4f);
        }

        private static readonly Vector3[] LPath = { Vector3.zero, new(4f, 0f, 0f), new(4f, 3f, 0f) };

        [Test]
        public void TrimEnd_CutsAlongPath()
        {
            var trimmed = AttackMotionMath.TrimEnd(LPath, 1.5f);
            Assert.AreEqual(3, trimmed.Count);
            Assert.That(Vector3.Distance(new Vector3(4f, 1.5f, 0f), trimmed[^1]), Is.LessThan(1e-4f));
        }

        [Test]
        public void TrimEnd_CutInsideFirstSegment()
        {
            var trimmed = AttackMotionMath.TrimEnd(LPath, 5f);
            Assert.AreEqual(2, trimmed.Count);
            Assert.That(Vector3.Distance(new Vector3(2f, 0f, 0f), trimmed[^1]), Is.LessThan(1e-4f));
        }

        [Test]
        public void TrimEnd_StopLongerThanPath_KeepsStartOnly()
        {
            var trimmed = AttackMotionMath.TrimEnd(LPath, 10f);
            Assert.AreEqual(1, trimmed.Count);
            Assert.AreEqual(Vector3.zero, trimmed[0]);
        }

        [Test]
        public void Evaluate_ByLength()
        {
            Assert.That(Vector3.Distance(Vector3.zero, AttackMotionMath.Evaluate(LPath, 0f)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(new Vector3(3.5f, 0f, 0f), AttackMotionMath.Evaluate(LPath, 0.5f)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(new Vector3(4f, 3f, 0f), AttackMotionMath.Evaluate(LPath, 1f)), Is.LessThan(1e-4f));
        }
    }
}
