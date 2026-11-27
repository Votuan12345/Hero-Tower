using HeroTower.Hero;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class HeroDatabaseTests
    {
        private HeroDatabaseSO _db;
        private HeroDataSO _default;
        private HeroDataSO _other;

        [SetUp]
        public void SetUp()
        {
            _default = ScriptableObject.CreateInstance<HeroDataSO>();
            _default.heroId = "Default_hero";
            _other = ScriptableObject.CreateInstance<HeroDataSO>();
            _other.heroId = "Chrono_knight";
            _db = ScriptableObject.CreateInstance<HeroDatabaseSO>();

            var so = new SerializedObject(_db);
            var heroes = so.FindProperty("heroes");
            heroes.arraySize = 2;
            heroes.GetArrayElementAtIndex(0).objectReferenceValue = _default;
            heroes.GetArrayElementAtIndex(1).objectReferenceValue = _other;
            so.FindProperty("defaultHero").objectReferenceValue = _default;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_db);
            Object.DestroyImmediate(_default);
            Object.DestroyImmediate(_other);
        }

        [Test]
        public void FindOrDefault_KnownId_ReturnsHero() =>
            Assert.AreSame(_other, _db.FindOrDefault("Chrono_knight"));

        [Test]
        public void FindOrDefault_UnknownId_ReturnsDefault() =>
            Assert.AreSame(_default, _db.FindOrDefault("Removed_hero"));

        [Test]
        public void FindOrDefault_Empty_ReturnsDefault()
        {
            Assert.AreSame(_default, _db.FindOrDefault(string.Empty));
            Assert.AreSame(_default, _db.FindOrDefault(null));
        }

        [Test]
        public void Heroes_ListsAll() => Assert.AreEqual(2, _db.Heroes.Count);
    }
}
