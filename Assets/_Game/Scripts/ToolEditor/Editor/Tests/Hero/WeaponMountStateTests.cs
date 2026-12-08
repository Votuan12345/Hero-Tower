using HeroTower.Player;
using NUnit.Framework;

namespace HeroTower.Tests.Hero
{
    public class WeaponMountStateTests
    {
        [Test]
        public void StartsMounted() => Assert.IsTrue(new WeaponMountState().Mounted);

        [Test]
        public void Dismount_ThenTakeOff_Remounts()
        {
            var s = new WeaponMountState();
            Assert.IsTrue(s.Dismount());
            Assert.IsFalse(s.Mounted);
            Assert.IsTrue(s.OnTakeOff());
            Assert.IsTrue(s.Mounted);
        }

        [Test]
        public void TakeOffWhileMounted_NoChange() => Assert.IsFalse(new WeaponMountState().OnTakeOff());

        [Test]
        public void DismountTwice_SecondNoChange()
        {
            var s = new WeaponMountState();
            s.Dismount();
            Assert.IsFalse(s.Dismount());
        }
    }
}
