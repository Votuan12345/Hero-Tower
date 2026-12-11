using HeroTower.Entities;
using HeroTower.Hero;
using HeroTower.Player;
using NUnit.Framework;
using UnityEditor;

namespace HeroTower.Tests.Hero
{
    public class ShadowPrinceWeaponDataTests
    {
        private const string Dir = "Assets/_Game/Data/Configs/Hero/ShadowPrince/";
        private const string BookPath = Dir + "Weapon_Book_Shadow_1.asset";
        private const string Orb2Path = Dir + "Weapon_Orb_Shadow_2.asset";
        private const string Orb3Path = Dir + "Weapon_Orb_Shadow_3.asset";
        private const string SpineDir = "Assets/_Game/Model_Spine/Character/Shadow Prince/";

        [TestCase(BookPath)]
        [TestCase(Orb2Path)]
        [TestCase(Orb3Path)]
        public void Book_EveryHitEventCountsAsOneSignal(string path)
        {
            var book = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path);
            Assert.IsNotNull(book);
            foreach (var seq in new[] { book.attackA, book.attackB, book.attackC, book.attackChest, book.attackTrap })
            foreach (var step in seq.steps)
            foreach (var hit in step.hitEvents)
                Assert.AreEqual(1, BowShotPlanner.CountHitSignals(hit), step.animationName);
        }

        [TestCase(BookPath)]
        [TestCase(Orb2Path)]
        [TestCase(Orb3Path)]
        public void Book_OrbStepsAreCastProjectile_OtherStepsWorldTarget(string path)
        {
            var book = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path);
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
    
        [Test]
        public void Tiers_2And3_UseNewSpineSkins()
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDataSO>(Dir + "Hero_ShadowPrince.asset");
            Assert.IsNotNull(hero);
            var skinByTier = new System.Collections.Generic.Dictionary<string, string>
            {
                { "Weapon_Sword_1", "weapon/luoi_hai" }, { "Weapon_Sword_2", "weapon/luoi_hai2" }, { "Weapon_Sword_3", "weapon/luoi_hai2" },
                { "Weapon_Bow_1", "weapon/quyen_sach" }, { "Weapon_Bow_2", "weapon/quacau" }, { "Weapon_Bow_3", "weapon/quacau" },
            };
            foreach (var pair in hero.weapons)
                if (skinByTier.TryGetValue(pair.source.name, out var skin))
                    Assert.AreEqual(skin, pair.hero.skinName, pair.source.name);
            var clothesBySource = new System.Collections.Generic.Dictionary<string, string>
            {
                { "Skin_1", "clothes/co_ao_choang" }, { "Skin_2", "clothes/wing" }, { "Skin_3", "clothes/wing" },
            };
            foreach (var pair in hero.skins)
                if (clothesBySource.TryGetValue(pair.source.name, out var skin))
                    Assert.AreEqual(skin, pair.hero.skinName, pair.source.name);
        }

        [TestCase("Weapon_Scythe_Shadow_2.asset", false)]
        [TestCase("Weapon_Scythe_Shadow_3.asset", false)]
        [TestCase("Weapon_Orb_Shadow_2.asset", true)]
        [TestCase("Weapon_Orb_Shadow_3.asset", false)]
        public void Tiers_2And3_UseTierVfx(string asset, bool keepsPumpkin)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Dir + asset));
            var it = so.GetIterator();
            int checkedRefs = 0;
            while (it.Next(true))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                if (it.name != "vfxPrefab" && it.name != "hitVfxPrefab" && it.name != "flyArrowPrefabOverride") continue;
                var path = AssetDatabase.GetAssetPath(it.objectReferenceValue);
                checkedRefs++;
                if (keepsPumpkin && path.Contains("Shadow_PumpkinDrop")) continue;
                StringAssert.Contains("/Tiers/", path, it.propertyPath);
            }
            Assert.Greater(checkedRefs, 0);
        }

        [Test]
        public void SpineData_HasEveryConfiguredSkinAndAnimation()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Spine.Unity.SpineAtlasAsset>(SpineDir + "hero_Shadow_prince_Atlas.asset");
            Assert.AreEqual(2, atlas.materials.Length, "atlas has 2 pages; scythe regions are on page 2");
            var data = AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(SpineDir + "hero_Shadow_prince_SkeletonData.asset").GetSkeletonData(true);
            var hero = AssetDatabase.LoadAssetAtPath<HeroDataSO>(Dir + "Hero_ShadowPrince.asset");
            foreach (var pair in hero.weapons) Assert.IsNotNull(data.FindSkin(pair.hero.skinName), pair.hero.skinName);
            foreach (var pair in hero.skins) Assert.IsNotNull(data.FindSkin(pair.hero.skinName), pair.hero.skinName);
            foreach (var entry in hero.locomotion)
            {
                Assert.IsNotNull(data.FindAnimation(entry.idle), entry.idle);
                foreach (var move in entry.moves) Assert.IsNotNull(data.FindAnimation(move), move);
            }
        }
    }
}
