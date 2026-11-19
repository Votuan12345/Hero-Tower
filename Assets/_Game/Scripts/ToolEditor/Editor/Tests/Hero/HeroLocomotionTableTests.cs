using System.Collections.Generic;
using HeroTower.Hero;
using HeroTower.Shared;
using NUnit.Framework;

namespace HeroTower.Tests.Hero
{
    public class HeroLocomotionTableTests
    {
        private static HeroLocomotionEntry Entry(string idle, ClothesType? clothes = null, WeaponType? weapon = null, params string[] moves) =>
            new()
            {
                anyClothes = !clothes.HasValue,
                clothes = clothes ?? default,
                anyWeapon = !weapon.HasValue,
                weapon = weapon ?? default,
                idle = idle,
                moves = new List<string>(moves)
            };

        [Test]
        public void TryResolve_NoEntries_ReturnsFalse()
        {
            var table = new HeroLocomotionTable(new List<HeroLocomotionEntry>());
            Assert.IsFalse(table.TryResolve(ClothesType.Original, WeaponType.Unarmed, out _, out _));
            Assert.IsFalse(new HeroLocomotionTable(null).TryResolve(ClothesType.Original, WeaponType.Unarmed, out _, out _));
        }

        [Test]
        public void TryResolve_ExactMatchBeatsWildcard()
        {
            var table = new HeroLocomotionTable(new List<HeroLocomotionEntry>
            {
                Entry("idle_any"),
                Entry("idle_cloud", ClothesType.Armor, WeaponType.Bow, "move_cloud"),
                Entry("idle_bow", null, WeaponType.Bow)
            });

            Assert.IsTrue(table.TryResolve(ClothesType.Armor, WeaponType.Bow, out var idle, out var moves));
            Assert.AreEqual("idle_cloud", idle);
            CollectionAssert.AreEqual(new[] { "move_cloud" }, moves);
        }

        [Test]
        public void TryResolve_ClothesOnlyBeatsAnyAny()
        {
            var table = new HeroLocomotionTable(new List<HeroLocomotionEntry>
            {
                Entry("idle_any"),
                Entry("idle_wings", ClothesType.Armor)
            });

            Assert.IsTrue(table.TryResolve(ClothesType.Armor, WeaponType.Sword, out var idle, out _));
            Assert.AreEqual("idle_wings", idle);
        }

        [Test]
        public void TryResolve_TieUsesFirstEntry()
        {
            var table = new HeroLocomotionTable(new List<HeroLocomotionEntry>
            {
                Entry("first", ClothesType.Armor),
                Entry("second", null, WeaponType.Bow)
            });

            Assert.IsTrue(table.TryResolve(ClothesType.Armor, WeaponType.Bow, out var idle, out _));
            Assert.AreEqual("first", idle);
        }

        [Test]
        public void TryResolve_NoMatch_ReturnsFalse()
        {
            var table = new HeroLocomotionTable(new List<HeroLocomotionEntry>
            {
                Entry("idle_cloud", null, WeaponType.Bow)
            });

            Assert.IsFalse(table.TryResolve(ClothesType.Original, WeaponType.Sword, out _, out _));
        }
    }
}
