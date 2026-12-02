using HeroTower.Entities;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Combat
{
    public class HitVfxScaleTests
    {
        [Test]
        public void Disabled_ReturnsZero()
        {
            var hit = new AttackHitEvent { scaleHitVfxByTargetHeight = false };
            Assert.AreEqual(0f, hit.GetHitVfxWorldScale(12f));
        }

        [Test]
        public void Enabled_ScalesByHeightOverReference()
        {
            var hit = new AttackHitEvent { scaleHitVfxByTargetHeight = true, hitVfxReferenceHeight = 6f, hitVfxScaleRange = new Vector2(0.5f, 3f) };
            Assert.AreEqual(1.5f, hit.GetHitVfxWorldScale(9f), 1e-4f);
        }

        [Test]
        public void GroundHitVfx_KillOnly_PlaysOnlyOnKillingDamagingHit()
        {
            var hit = new AttackHitEvent { groundHitVfxPrefab = new GameObject("g"), groundHitVfxKillOnly = true };
            try
            {
                Assert.IsTrue(hit.ShouldPlayGroundHitVfx(true, true));
                Assert.IsFalse(hit.ShouldPlayGroundHitVfx(true, false));
                Assert.IsFalse(hit.ShouldPlayGroundHitVfx(false, false));
            }
            finally { Object.DestroyImmediate(hit.groundHitVfxPrefab); }
        }

        [Test]
        public void GroundHitVfx_EveryHit_PlaysOnAnyDamagingHit()
        {
            var hit = new AttackHitEvent { groundHitVfxPrefab = new GameObject("g"), groundHitVfxKillOnly = false };
            try
            {
                Assert.IsTrue(hit.ShouldPlayGroundHitVfx(true, false));
                Assert.IsTrue(hit.ShouldPlayGroundHitVfx(true, true));
                Assert.IsFalse(hit.ShouldPlayGroundHitVfx(false, false));
            }
            finally { Object.DestroyImmediate(hit.groundHitVfxPrefab); }
        }

        [Test]
        public void GroundHitVfx_NoPrefab_NeverPlays()
        {
            var hit = new AttackHitEvent { groundHitVfxKillOnly = false };
            Assert.IsFalse(hit.ShouldPlayGroundHitVfx(true, true));
        }

        [Test]
        public void Enabled_ClampsToRange()
        {
            var hit = new AttackHitEvent { scaleHitVfxByTargetHeight = true, hitVfxReferenceHeight = 6f, hitVfxScaleRange = new Vector2(0.8f, 2.5f) };
            Assert.AreEqual(0.8f, hit.GetHitVfxWorldScale(1f), 1e-4f);
            Assert.AreEqual(2.5f, hit.GetHitVfxWorldScale(19.4f), 1e-4f);
        }
    }
}
