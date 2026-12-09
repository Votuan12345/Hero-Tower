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

        [Test]
        public void Book_OrbStepsAreCastProjectile_OtherStepsWorldTarget()
        {
            var book = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(BookPath);
            Assert.IsNotNull(book);
            foreach (var seq in new[] { book.attackA, book.attackB, book.attackC, book.attackChest, book.attackTrap })
            foreach (var step in seq.steps)
            {
                if (step.animationName == "anim_tam_xa/attack2.1")
                {
                    Assert.AreEqual(BowStepDelivery.CastProjectile, step.delivery, step.animationName);
                    Assert.IsNotNull(step.flyArrowPrefabOverride, step.animationName);
                    Assert.Greater(step.releaseDelay, 0f);
                    Assert.AreEqual(BowShotMode.GroupPerEnemy, step.hitEvents[0].shotMode);
                    Assert.AreEqual(1, BowShotPlanner.CountStepHitSignals(step, 0));
                }
                else
                {
                    Assert.AreEqual(BowStepDelivery.WorldTarget, step.delivery, step.animationName);
                }
            }
        }
    }
}
