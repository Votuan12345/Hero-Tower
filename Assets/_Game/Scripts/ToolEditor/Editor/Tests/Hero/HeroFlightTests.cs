using System.Collections.Generic;
using HeroTower.Hero;
using HeroTower.Shared;
using NUnit.Framework;

namespace HeroTower.Tests.Hero
{
    public class HeroFlightTests
    {
        private static HeroLocomotionTable WingsTable() => new(new List<HeroLocomotionEntry>
        {
            new() { anyClothes = true, anyWeapon = true, idle = "idle", moves = new List<string> { "move" } },
            new() { anyClothes = false, clothes = ClothesType.Armor, anyWeapon = true, idle = "idle",
                moves = new List<string> { "fly" }, flyHeight = 1f, flyAnimLift = 1.5f }
        });

        [Test]
        public void WalkingRow_DoesNotFly()
        {
            Assert.IsFalse(WingsTable().Resolve(ClothesType.Original, WeaponType.Sword).Flies);
        }

        [Test]
        public void WingRow_Flies()
        {
            Assert.IsTrue(WingsTable().Resolve(ClothesType.Armor, WeaponType.Bow).Flies);
        }

        [Test]
        public void AirborneOffset_KeepsFeetAtFlyHeight()
        {
            var entry = WingsTable().Resolve(ClothesType.Armor, WeaponType.Bow);
            Assert.AreEqual(-0.5f, entry.AirborneOffset, 1e-5f);
            Assert.AreEqual(1f, entry.flyAnimLift + entry.AirborneOffset, 1e-5f);
        }

        [Test]
        public void GroundedOffset_CancelsAnimLift()
        {
            var entry = WingsTable().Resolve(ClothesType.Armor, WeaponType.Bow);
            Assert.AreEqual(0f, entry.flyAnimLift + entry.GroundedOffset, 1e-5f);
        }

        [Test]
        public void EmptyTable_ResolvesNull()
        {
            Assert.IsNull(new HeroLocomotionTable(null).Resolve(ClothesType.Armor, WeaponType.Bow));
        }
    }
}
