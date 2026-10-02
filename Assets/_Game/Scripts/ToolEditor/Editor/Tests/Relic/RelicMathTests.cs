using HeroTower.Relic;
using NUnit.Framework;

namespace HeroTower.Tests.Relic
{
    public class RelicMathTests
    {
        [TestCase(2.5f, 3)]
        [TestCase(-2.5f, -3)]
        [TestCase(35.55f, 36)]
        [TestCase(7.4f, 7)]
        [TestCase(0f, 0)]
        public void RoundHalfUp_RoundsHalfAwayFromZero(float input, int expected)
            => Assert.AreEqual(expected, RelicMath.RoundHalfUp(input));

        [Test]
        public void Scale_GddExample() => Assert.AreEqual(36, RelicMath.Scale(237, 0.15f));

        [Test]
        public void PowerValue_AdditiveScale_KeepsSign()
        {
            Assert.AreEqual(30, PowerValue.Additive(20).Scale(1.5f).Delta);
            Assert.AreEqual(-30, PowerValue.Additive(-20).Scale(1.5f).Delta);
            Assert.AreEqual(8, PowerValue.Additive(5).Scale(1.5f).Delta);
        }

        [Test]
        public void PowerValue_MultiplierScale_MultipliesFactor()
        {
            var v = PowerValue.Multiplier(2f).Scale(1.5f).Scale(2f);
            Assert.AreEqual(6f, v.Factor, 1e-4f);
            Assert.AreEqual(60, v.ApplyTo(10));
        }

        [Test]
        public void PowerValue_ApplyTo_Additive() => Assert.AreEqual(7, PowerValue.Additive(-3).ApplyTo(10));
    }
}
