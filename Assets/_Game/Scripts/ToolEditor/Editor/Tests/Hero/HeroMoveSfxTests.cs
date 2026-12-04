using System.Collections.Generic;
using HeroTower.Hero;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class HeroMoveSfxTests
    {
        private AudioClip _run;
        private AudioClip _fly;

        [SetUp]
        public void SetUp()
        {
            _run = AudioClip.Create("run", 64, 1, 44100, false);
            _fly = AudioClip.Create("fly", 64, 1, 44100, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_run);
            Object.DestroyImmediate(_fly);
        }

        private HeroLocomotionTable WingsTable() => new(new List<HeroLocomotionEntry>
        {
            new() { anyClothes = false, clothes = ClothesType.Armor, anyWeapon = true, idle = "idle", moves = new List<string> { "fly" }, moveLoopSfx = _fly }
        });

        [Test]
        public void WithoutWings_UsesFallback() =>
            Assert.AreSame(_run, WingsTable().ResolveMoveLoopSfx(ClothesType.Original, WeaponType.Sword, _run));

        [Test]
        public void WithWings_UsesEntryClip() =>
            Assert.AreSame(_fly, WingsTable().ResolveMoveLoopSfx(ClothesType.Armor, WeaponType.Bow, _run));

        [Test]
        public void MatchedEntryWithoutClip_UsesFallback()
        {
            var table = new HeroLocomotionTable(new List<HeroLocomotionEntry>
            {
                new() { anyClothes = true, anyWeapon = true, idle = "idle" }
            });
            Assert.AreSame(_run, table.ResolveMoveLoopSfx(ClothesType.Armor, WeaponType.Bow, _run));
        }

        [Test]
        public void MoreSpecificEntryWins_EvenWithoutClip()
        {
            var table = new HeroLocomotionTable(new List<HeroLocomotionEntry>
            {
                new() { anyClothes = false, clothes = ClothesType.Armor, anyWeapon = true, idle = "idle", moveLoopSfx = _fly },
                new() { anyClothes = false, clothes = ClothesType.Armor, anyWeapon = false, weapon = WeaponType.Unarmed, idle = "idle_ground" }
            });
            Assert.AreSame(_run, table.ResolveMoveLoopSfx(ClothesType.Armor, WeaponType.Unarmed, _run));
            Assert.AreSame(_fly, table.ResolveMoveLoopSfx(ClothesType.Armor, WeaponType.Sword, _run));
        }

        [Test]
        public void NullEntries_UsesFallback() =>
            Assert.AreSame(_run, new HeroLocomotionTable(null).ResolveMoveLoopSfx(ClothesType.Armor, WeaponType.Bow, _run));
    }
}
