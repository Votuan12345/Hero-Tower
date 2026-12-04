using HeroTower.Entities;
using HeroTower.Level;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HeroTower.Tests.Level
{
    public class EntityPoolManagerTests
    {
        private GameObject _root;
        private GameObject _normalPrefab;
        private GameObject _heroPrefab;
        private ItemDataSO _data;
        private EntityPoolManager _pools;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("PoolRoot");
            _normalPrefab = new GameObject("Item_Sword_1", typeof(ItemEntity));
            _heroPrefab = new GameObject("Item_Sword_Chrono", typeof(ItemEntity));
            _data = ScriptableObject.CreateInstance<ItemDataSO>();
            _pools = new EntityPoolManager(_root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_normalPrefab);
            Object.DestroyImmediate(_heroPrefab);
            Object.DestroyImmediate(_data);
        }

        private ItemEntity GetAndRelease(GameObject prefab, bool heroItemPool)
        {
            var e = _pools.Get<ItemEntity>(_data, prefab, themedPool: false, heroItemPool: heroItemPool);
            _pools.Release(e);
            return e;
        }

        [Test]
        public void ClearHeroItemPools_HeroPoolRecreated_NormalPoolKept()
        {
            var normal = GetAndRelease(_normalPrefab, heroItemPool: false);
            var hero = GetAndRelease(_heroPrefab, heroItemPool: true);

            // ObjectPool.Clear dùng Object.Destroy → EditMode log lỗi này cho instance skin bị dọn.
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            _pools.ClearHeroItemPools();

            Assert.AreSame(normal, GetAndRelease(_normalPrefab, heroItemPool: false));
            Assert.AreNotSame(hero, GetAndRelease(_heroPrefab, heroItemPool: true));
        }

        [Test]
        public void HeroPool_WithoutClear_ReusesInstance()
        {
            var hero = GetAndRelease(_heroPrefab, heroItemPool: true);
            Assert.AreSame(hero, GetAndRelease(_heroPrefab, heroItemPool: true));
        }
    }
}
