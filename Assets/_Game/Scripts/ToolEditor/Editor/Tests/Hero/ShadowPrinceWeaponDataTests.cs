using HeroTower.Entities;
using HeroTower.Player;
using NUnit.Framework;
using UnityEditor;

namespace HeroTower.Tests.Hero
{
    public class ShadowPrinceWeaponDataTests
    {
        private const string BookPath = "Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Book_Shadow.asset";

        [Test]
        public void Book_EveryHitEventCountsAsOneSignal()
        {
            var book = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(BookPath);
            Assert.IsNotNull(book);
            foreach (var seq in new[] { book.attackA, book.attackB, book.attackC, book.attackChest, book.attackTrap })
            foreach (var step in seq.steps)
            foreach (var hit in step.hitEvents)
                Assert.AreEqual(1, BowShotPlanner.CountHitSignals(hit), step.animationName);
        }
    }
}
