using HeroTower.Player;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class WorldVfxTravelTests
    {
        private static readonly Vector3 Anchor = new(5f, 0f, 0f);
        private static readonly Vector3 Caster = new(1f, 0f, 0f);
        private static readonly Vector3 Offset = new(0f, 1f, 0f);

        [Test]
        public void SpawnPosition_NoTravel_IsAnchorPlusOffset() =>
            Assert.AreEqual(new Vector3(5f, 1f, 0f), WorldVfxTravel.SpawnPosition(Anchor, Caster, Offset, false));

        [Test]
        public void SpawnPosition_Travel_IsCasterPlusOffset() =>
            Assert.AreEqual(new Vector3(1f, 1f, 0f), WorldVfxTravel.SpawnPosition(Anchor, Caster, Offset, true));

        [Test]
        public void HeadingDegrees_PointsAlongTravel()
        {
            Assert.AreEqual(0f, WorldVfxTravel.HeadingDegrees(Caster, Anchor), 1e-3f);
            Assert.AreEqual(180f, WorldVfxTravel.HeadingDegrees(Anchor, Caster), 1e-3f);
            Assert.AreEqual(45f, WorldVfxTravel.HeadingDegrees(Vector3.zero, new Vector3(1f, 1f, 0f)), 1e-3f);
        }

        [Test]
        public void Evaluate_ClampsT()
        {
            Assert.AreEqual(Caster, WorldVfxTravel.Evaluate(Caster, Anchor, -1f));
            Assert.AreEqual(Anchor, WorldVfxTravel.Evaluate(Caster, Anchor, 2f));
            Assert.AreEqual(new Vector3(3f, 0f, 0f), WorldVfxTravel.Evaluate(Caster, Anchor, 0.5f));
        }
    }
}
