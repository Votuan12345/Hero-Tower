using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Hero;
using HeroTower.Shared;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HeroTower.Tests.Hero
{
    public class HeroLoadoutTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Make<T>(string name) where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            o.name = name;
            _created.Add(o);
            return o;
        }

        private WeaponDataSO Weapon(string name, WeaponType type = WeaponType.Sword, Sprite mapSprite = null)
        {
            var w = Make<WeaponDataSO>(name);
            w.weaponType = type;
            w.mapSprite = mapSprite;
            return w;
        }

        private SkinDataSO Skin(string name, ClothesType type = ClothesType.Armor, Sprite mapSprite = null)
        {
            var s = Make<SkinDataSO>(name);
            s.clothesType = type;
            s.mapSprite = mapSprite;
            return s;
        }

        private Sprite MakeSprite(string name)
        {
            var tex = new Texture2D(2, 2);
            _created.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            sprite.name = name;
            _created.Add(sprite);
            return sprite;
        }

        private HeroDataSO Hero(string id = "Test_hero")
        {
            var h = Make<HeroDataSO>(id);
            h.heroId = id;
            return h;
        }

        [Test]
        public void ResolveWeapon_MappedPair_ReturnsHeroAsset()
        {
            var source = Weapon("Sword_1");
            var mine = Weapon("Hero_Sword_1");
            var hero = Hero();
            hero.weapons.Add(new HeroWeaponPair { source = source, hero = mine });

            Assert.AreSame(mine, HeroLoadout.From(hero).ResolveWeapon(source));
        }

        [Test]
        public void ResolveWeapon_MissingPair_ReturnsSource()
        {
            var source = Weapon("Sword_2");
            Assert.AreSame(source, HeroLoadout.From(Hero()).ResolveWeapon(source));
        }

        [Test]
        public void ResolveWeapon_PairWithEmptyHero_ReturnsSource()
        {
            var source = Weapon("Sword_3");
            var hero = Hero();
            hero.weapons.Add(new HeroWeaponPair { source = source, hero = null });

            Assert.AreSame(source, HeroLoadout.From(hero).ResolveWeapon(source));
        }

        [Test]
        public void ResolveWeapon_Null_ReturnsNull()
        {
            Assert.IsNull(HeroLoadout.From(Hero()).ResolveWeapon(null));
        }

        [Test]
        public void ResolveSkin_ThreeArmorTiers_MapIndependently()
        {
            var s1 = Skin("Skin_1"); var s2 = Skin("Skin_2"); var s3 = Skin("Skin_3");
            var h1 = Skin("H_1"); var h2 = Skin("H_2"); var h3 = Skin("H_3");
            var hero = Hero();
            hero.skins.Add(new HeroSkinPair { source = s1, hero = h1 });
            hero.skins.Add(new HeroSkinPair { source = s2, hero = h2 });
            hero.skins.Add(new HeroSkinPair { source = s3, hero = h3 });
            var loadout = HeroLoadout.From(hero);

            Assert.AreSame(h1, loadout.ResolveSkin(s1));
            Assert.AreSame(h2, loadout.ResolveSkin(s2));
            Assert.AreSame(h3, loadout.ResolveSkin(s3));
        }

        [Test]
        public void Identity_ReturnsSourceUnchanged()
        {
            var w = Weapon("Bow_1", WeaponType.Bow);
            var s = Skin("Skin_1");
            Assert.AreSame(w, HeroLoadout.Identity.ResolveWeapon(w));
            Assert.AreSame(s, HeroLoadout.Identity.ResolveSkin(s));
        }

        [Test]
        public void GodWeaponOr_Filled_ReturnsGod()
        {
            var god = Weapon("God");
            var hero = Hero();
            hero.godWeapon = god;

            Assert.AreSame(god, HeroLoadout.From(hero).GodWeaponOr(Weapon("Current")));
        }

        [Test]
        public void GodWeaponOr_Empty_KeepsCurrent()
        {
            var current = Weapon("Current");
            Assert.AreSame(current, HeroLoadout.From(Hero()).GodWeaponOr(current));
        }

        [Test]
        public void GodSkinOr_Filled_ReturnsGod()
        {
            var god = Skin("God", ClothesType.Armor_God);
            var hero = Hero();
            hero.godSkin = god;

            Assert.AreSame(god, HeroLoadout.From(hero).GodSkinOr(Skin("Current")));
        }

        [Test]
        public void GodSkinOr_Empty_KeepsCurrent()
        {
            var current = Skin("Current");
            Assert.AreSame(current, HeroLoadout.From(Hero()).GodSkinOr(current));
        }

        [Test]
        public void ResolveMapSprite_WeaponItem_ReturnsHeroSprite()
        {
            var sprite = MakeSprite("hero_sword");
            var source = Weapon("Sword_1");
            var hero = Hero();
            hero.weapons.Add(new HeroWeaponPair { source = source, hero = Weapon("Hero_Sword_1", WeaponType.Sword, sprite) });
            var item = Make<ItemDataSO>("Item_Sword");
            item.weaponData = source;

            Assert.AreSame(sprite, HeroLoadout.From(hero).ResolveMapSprite(item));
        }

        [Test]
        public void ResolveMapSprite_SkinItem_ReturnsHeroSprite()
        {
            var sprite = MakeSprite("hero_armor");
            var source = Skin("Skin_1");
            var hero = Hero();
            hero.skins.Add(new HeroSkinPair { source = source, hero = Skin("Hero_Skin_1", ClothesType.Armor, sprite) });
            var item = Make<ItemDataSO>("Item_Armor");
            item.skinData = source;

            Assert.AreSame(sprite, HeroLoadout.From(hero).ResolveMapSprite(item));
        }

        [Test]
        public void ResolveMapSprite_NoOverride_ReturnsNull()
        {
            var source = Weapon("Sword_1");
            var hero = Hero();
            hero.weapons.Add(new HeroWeaponPair { source = source, hero = Weapon("Hero_Sword_1") });
            var item = Make<ItemDataSO>("Item_Sword");
            item.weaponData = source;

            Assert.IsNull(HeroLoadout.From(hero).ResolveMapSprite(item));
        }

        [Test]
        public void ResolveMapSprite_NonEquipment_ReturnsNull()
        {
            Assert.IsNull(HeroLoadout.From(Hero()).ResolveMapSprite(Make<ItemDataSO>("Buff")));
            Assert.IsNull(HeroLoadout.From(Hero()).ResolveMapSprite(null));
        }

        [Test]
        public void From_LogMissingFalse_DoesNotWarn()
        {
            var loadout = HeroLoadout.From(Hero(), logMissing: false);
            loadout.ResolveWeapon(Weapon("God_On_Map"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void From_MissingPair_WarnsOncePerSource()
        {
            var loadout = HeroLoadout.From(Hero());
            var source = Weapon("Sword_Missing");
            LogAssert.Expect(LogType.Warning, new Regex("Sword_Missing"));
            loadout.ResolveWeapon(source);
            loadout.ResolveWeapon(source);
            LogAssert.NoUnexpectedReceived();
        }

        private GameObject ItemPrefab(string name, bool withItemEntity = true)
        {
            var go = new GameObject(name);
            _created.Add(go);
            if (withItemEntity) go.AddComponent<ItemEntity>();
            return go;
        }

        private ItemDataSO Item(WeaponDataSO weapon = null, SkinDataSO skin = null)
        {
            var item = Make<ItemDataSO>("Item");
            item.weaponData = weapon;
            item.skinData = skin;
            return item;
        }

        [Test]
        public void ResolveMapItemPrefab_WeaponTiersToOneSkinWeapon_AllReturnSkinPrefab()
        {
            var prefab = ItemPrefab("Item_Sword_Chrono");
            var mine = Weapon("Chrono_Sword");
            mine.mapItemPrefab = prefab;
            var hero = Hero();
            var tiers = new[] { Weapon("Sword_1"), Weapon("Sword_2"), Weapon("Sword_3") };
            foreach (var t in tiers) hero.weapons.Add(new HeroWeaponPair { source = t, hero = mine });
            var loadout = HeroLoadout.From(hero);

            foreach (var t in tiers)
                Assert.AreSame(prefab, loadout.ResolveMapItemPrefab(Item(weapon: t)));
        }

        [Test]
        public void ResolveMapItemPrefab_Skin_ReturnsSkinPrefab()
        {
            var prefab = ItemPrefab("Item_Armor_Chrono");
            var source = Skin("Skin_1");
            var mine = Skin("Chrono_Armor");
            mine.mapItemPrefab = prefab;
            var hero = Hero();
            hero.skins.Add(new HeroSkinPair { source = source, hero = mine });

            Assert.AreSame(prefab, HeroLoadout.From(hero).ResolveMapItemPrefab(Item(skin: source)));
        }

        [Test]
        public void ResolveMapItemPrefab_FieldEmpty_ReturnsNull()
        {
            var source = Weapon("Sword_1");
            var hero = Hero();
            hero.weapons.Add(new HeroWeaponPair { source = source, hero = Weapon("Chrono_Sword") });

            Assert.IsNull(HeroLoadout.From(hero).ResolveMapItemPrefab(Item(weapon: source)));
        }

        [Test]
        public void ResolveMapItemPrefab_NotInTable_ReturnsNull()
        {
            Assert.IsNull(HeroLoadout.From(Hero(), logMissing: false).ResolveMapItemPrefab(Item(weapon: Weapon("God_On_Map"))));
        }

        [Test]
        public void ResolveMapItemPrefab_NonEquipmentItem_ReturnsNull()
        {
            var loadout = HeroLoadout.From(Hero());
            Assert.IsNull(loadout.ResolveMapItemPrefab(Item()));
            Assert.IsNull(loadout.ResolveMapItemPrefab(null));
        }

        [Test]
        public void ResolveMapItemPrefab_Identity_ReturnsNull()
        {
            Assert.IsNull(HeroLoadout.Identity.ResolveMapItemPrefab(Item(weapon: Weapon("Sword_1"))));
        }

        [Test]
        public void ResolveMapItemPrefab_PrefabWithoutItemEntity_ReturnsNull()
        {
            var source = Weapon("Sword_1");
            var mine = Weapon("Chrono_Sword");
            mine.mapItemPrefab = ItemPrefab("Broken", withItemEntity: false);
            var hero = Hero();
            hero.weapons.Add(new HeroWeaponPair { source = source, hero = mine });

            Assert.IsNull(HeroLoadout.From(hero).ResolveMapItemPrefab(Item(weapon: source)));
        }

        [Test]
        public void HeroId_FromHero_ReturnsHeroId_IdentityNull()
        {
            Assert.AreEqual("Chrono", HeroLoadout.From(Hero("Chrono")).HeroId);
            Assert.IsNull(HeroLoadout.Identity.HeroId);
        }
    }
}
