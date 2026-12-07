using HeroTower.Hero;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class IdleVariantSchedulerTests
    {
        private static IdleVariantScheduler Make(string variant, float wait)
        {
            var s = new IdleVariantScheduler((min, max) => wait);
            s.Configure(variant, new Vector2(wait, wait));
            return s;
        }

        [Test]
        public void NoVariant_NeverFires()
        {
            var s = Make(null, 1f);
            Assert.IsFalse(s.Tick(10f, true));
            Assert.IsNull(s.Variant);
        }

        [Test]
        public void FiresAfterWaitWhileIdle()
        {
            var s = Make("spin", 2f);
            Assert.IsFalse(s.Tick(1.5f, true));
            Assert.IsTrue(s.Tick(0.6f, true));
            Assert.AreEqual("spin", s.Variant);
        }

        [Test]
        public void LeavingIdle_RestartsCount()
        {
            var s = Make("spin", 2f);
            Assert.IsFalse(s.Tick(1.5f, true));
            Assert.IsFalse(s.Tick(0.1f, false));
            Assert.IsFalse(s.Tick(1.5f, true));
            Assert.IsTrue(s.Tick(0.6f, true));
        }

        [Test]
        public void AfterFiring_WaitsAgain()
        {
            var s = Make("spin", 2f);
            Assert.IsTrue(s.Tick(2f, true));
            Assert.IsFalse(s.Tick(1f, true));
            Assert.IsTrue(s.Tick(1f, true));
        }

        [Test]
        public void Configure_UsesRandomWithinInterval()
        {
            float askedMin = -1f, askedMax = -1f;
            var s = new IdleVariantScheduler((min, max) => { askedMin = min; askedMax = max; return max; });
            s.Configure("spin", new Vector2(8f, 4f));
            s.Tick(0f, true);
            Assert.AreEqual(4f, askedMin);
            Assert.AreEqual(8f, askedMax);
        }
    }
}
