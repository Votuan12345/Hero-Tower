using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Relic;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Relic
{
    public class MapContentTrackerTests
    {
        [Test]
        public void RegisterUnregister_TracksMechanics()
        {
            var t = new MapContentTracker(); object a = new object(), b = new object();
            t.Register(a, RelicMechanic.Enemy); t.Register(b, RelicMechanic.Item | RelicMechanic.Weapon);
            Assert.AreEqual(RelicMechanic.Enemy | RelicMechanic.Item | RelicMechanic.Weapon, t.GetAvailable());
            t.Unregister(b);
            Assert.AreEqual(RelicMechanic.Enemy, t.GetAvailable());
        }

        [Test]
        public void SameMechanicFromTwoKeys_StaysUntilBothRemoved()
        {
            var t = new MapContentTracker(); object a = new object(), b = new object();
            t.Register(a, RelicMechanic.Bomb); t.Register(b, RelicMechanic.Bomb);
            t.Unregister(a);
            Assert.AreEqual(RelicMechanic.Bomb, t.GetAvailable());
            t.Unregister(b);
            Assert.AreEqual(RelicMechanic.None, t.GetAvailable());
        }

        [Test]
        public void ReRegister_ReplacesPrevious_AndClearEmpties()
        {
            var t = new MapContentTracker(); object a = new object();
            t.Register(a, RelicMechanic.Enemy); t.Register(a, RelicMechanic.Item);
            Assert.AreEqual(RelicMechanic.Item, t.GetAvailable());
            t.Unregister(a); t.Unregister(a);
            Assert.AreEqual(RelicMechanic.None, t.GetAvailable());
            t.Register(a, RelicMechanic.Enemy); t.Clear();
            Assert.AreEqual(RelicMechanic.None, t.GetAvailable());
        }
    }

    public class PhaseContentScannerTests
    {
        private static ItemDataSO Item(ItemType type, bool weapon = false)
        {
            var so = ScriptableObject.CreateInstance<ItemDataSO>();
            so.itemType = type;
            if (weapon) so.weaponData = ScriptableObject.CreateInstance<WeaponDataSO>();
            return so;
        }

        private static LevelConfigSO Config(params EntityEntry[] entries)
        {
            var config = ScriptableObject.CreateInstance<LevelConfigSO>();
            config.spawnConfigs = new List<NodeSpawnConfig> { new NodeSpawnConfig { entities = new List<EntityEntry>(entries) } };
            return config;
        }

        private static EntityEntry Entry(EntityDataSO data) => new EntityEntry { data = data };

        [Test]
        public void NullConfig_ReturnsNone() => Assert.AreEqual(RelicMechanic.None, PhaseContentScanner.Scan(null));

        [Test]
        public void Bomber_CountsEnemyAndBomb()
        {
            var config = Config(Entry(ScriptableObject.CreateInstance<BomberDataSO>()));
            Assert.AreEqual(RelicMechanic.Enemy | RelicMechanic.Bomb, PhaseContentScanner.Scan(config));
        }

        [Test]
        public void Boss_CountsEnemyOnly()
        {
            var config = Config(Entry(ScriptableObject.CreateInstance<BossEntityDataSO>()));
            Assert.AreEqual(RelicMechanic.Enemy, PhaseContentScanner.Scan(config));
        }

        [Test]
        public void AdsItem_NotCountedAsItem()
        {
            var ads = Entry(Item(ItemType.Buff)); ads.requireRewardedAd = true;
            Assert.AreEqual(RelicMechanic.None, PhaseContentScanner.Scan(Config(ads)));
        }

        [Test]
        public void Key_IsNone() => Assert.AreEqual(RelicMechanic.None, PhaseContentScanner.Scan(Config(Entry(Item(ItemType.Key)))));

        [Test]
        public void ItemTypeOverride_Applied()
        {
            var e = Entry(Item(ItemType.Buff)); e.useItemTypeOverride = true; e.itemTypeOverride = ItemType.DeBuff;
            Assert.AreEqual(RelicMechanic.NegativeItem | RelicMechanic.Item, PhaseContentScanner.Scan(Config(e)));
        }

        [Test]
        public void WeaponItem_CountsWeaponAndItem()
        {
            Assert.AreEqual(RelicMechanic.Weapon | RelicMechanic.Item,
                PhaseContentScanner.Scan(Config(Entry(Item(ItemType.Buff, weapon: true)))));
        }

        private static ItemDataSO TrapItem(bool isBomb, out GameObject prefab)
        {
            var so = Item(ItemType.DeBuff);
            prefab = new GameObject("TrapPrefab");
            var trap = prefab.AddComponent<TrapEntity>();
            var serialized = new UnityEditor.SerializedObject(trap);
            serialized.FindProperty("isBomb").boolValue = isBomb;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            so.prefab = prefab;
            return so;
        }

        [Test]
        public void BombTrap_CountsBombAndNegativeItem()
        {
            var data = TrapItem(true, out var prefab);
            try
            {
                Assert.AreEqual(RelicMechanic.Bomb | RelicMechanic.NegativeItem | RelicMechanic.Item,
                    PhaseContentScanner.Scan(Config(Entry(data))));
            }
            finally { Object.DestroyImmediate(prefab); }
        }

        [Test]
        public void NormalTrap_NotBomb()
        {
            var data = TrapItem(false, out var prefab);
            try
            {
                Assert.AreEqual(RelicMechanic.NegativeItem | RelicMechanic.Item, PhaseContentScanner.Scan(Config(Entry(data))));
            }
            finally { Object.DestroyImmediate(prefab); }
        }

        [Test]
        public void NullEntries_Ignored()
        {
            var config = Config(Entry(null));
            config.spawnConfigs.Add(null);
            Assert.AreEqual(RelicMechanic.None, PhaseContentScanner.Scan(config));
        }
    }
}
