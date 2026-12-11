using HeroTower.Entities;
using NUnit.Framework;
using UnityEditor;

namespace HeroTower.Tests.Hero
{
    public class ChronoCrossbowWeaponDataTests
    {
        private const string Dir = "Assets/_Game/Data/Configs/Hero/ChronoKnight/";

        [Test]
        public void Crossbow_UsesBowReleaseEventFromNockedArrow()
        {
            var crossbow = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Dir + "Weapon_Crossbow_Chrono.asset");
            Assert.IsNotNull(crossbow);
            Assert.AreEqual("arrow_release", crossbow.releaseEventOverride);
            Assert.AreEqual(BowLaunchOrigin.NockedArrow, crossbow.launchOrigin);
            Assert.IsNotNull(crossbow.idleArrowPrefab);
            Assert.IsNotNull(crossbow.flyArrowPrefab);
        }

        [Test]
        public void Gun_KeepsHeroDefaultRelease()
        {
            var gun = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Dir + "Weapon_Gun_Chrono.asset");
            Assert.IsNotNull(gun);
            Assert.IsTrue(string.IsNullOrEmpty(gun.releaseEventOverride));
            Assert.AreEqual(BowLaunchOrigin.HeroDefault, gun.launchOrigin);
        }
    }
}
