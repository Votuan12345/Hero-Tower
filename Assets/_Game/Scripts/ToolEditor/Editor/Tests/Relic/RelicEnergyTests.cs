using HeroTower.Relic;
using NUnit.Framework;

namespace HeroTower.Tests.Relic
{
    public class RelicEnergyTests
    {
        private class Dummy : RelicRuntime
        {
            public Dummy() : base(null) { }
        }

        [Test]
        public void Gain_BelowMax_DoesNotQueryEligibility()
        {
            var s = new RelicRunState(10, 5); int calls = 0;
            Assert.AreEqual(EnergyGainResult.None, s.GainEnergy(3, () => { calls++; return 5; }));
            Assert.AreEqual(3, s.Energy); Assert.AreEqual(0, calls);
        }

        [Test]
        public void Gain_Overflow_CapsAtMax_AndQueuesPopup()
        {
            var s = new RelicRunState(10, 5); s.GainEnergy(9, () => 5);
            Assert.AreEqual(EnergyGainResult.PopupPending, s.GainEnergy(4, () => 5));
            Assert.AreEqual(10, s.Energy); Assert.IsTrue(s.HasPendingPopup);
            Assert.IsTrue(s.TryConsumePendingPopup()); Assert.IsFalse(s.TryConsumePendingPopup());
        }

        [Test]
        public void FullWithFewEligible_TooltipOnlyOnNextGain_ThenRecoversWhenEligibleRises()
        {
            var s = new RelicRunState(10, 5);
            Assert.AreEqual(EnergyGainResult.None, s.GainEnergy(10, () => 2));
            Assert.IsFalse(s.HasPendingPopup);
            Assert.AreEqual(EnergyGainResult.MaxRelicTooltip, s.GainEnergy(1, () => 2));
            Assert.AreEqual(EnergyGainResult.PopupPending, s.GainEnergy(1, () => 3));
        }

        [Test]
        public void MaxRelicsOwned_KeepsFull_AndTooltips()
        {
            var s = new RelicRunState(10, 5);
            for (int i = 0; i < 5; i++) s.TryAdd(new Dummy());
            s.OnRelicChosen();
            Assert.AreEqual(10, s.Energy);
            Assert.AreEqual(EnergyGainResult.MaxRelicTooltip, s.GainEnergy(2, () => 9));
            Assert.IsFalse(s.HasPendingPopup);
        }

        [Test]
        public void OnRelicChosen_BelowMax_ResetsEnergy()
        {
            var s = new RelicRunState(10, 5); s.GainEnergy(10, () => 5); s.TryAdd(new Dummy()); s.OnRelicChosen();
            Assert.AreEqual(0, s.Energy); Assert.IsFalse(s.HasPendingPopup);
        }
    }
}
