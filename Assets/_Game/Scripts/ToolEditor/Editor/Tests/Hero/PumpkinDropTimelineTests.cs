using HeroTower.Hero;
using NUnit.Framework;

namespace HeroTower.Tests.Hero
{
    public class PumpkinDropTimelineTests
    {
        [Test]
        public void ImpactTime_Default() =>
            Assert.AreEqual(1.5335f, PumpkinDropTimeline.ImpactTime(2.367f, 2f, 0.1f, 0.25f), 1e-3f);

        [Test]
        public void ImpactTime_ZeroScale_NoDivideByZero() =>
            Assert.IsFalse(float.IsInfinity(PumpkinDropTimeline.ImpactTime(2.367f, 0f, 0.1f, 0.25f)));
    }
}
