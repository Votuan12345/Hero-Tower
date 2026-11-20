using HeroTower.Entities;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class ItemSpriteSwapTests
    {
        private Texture2D _tex;
        private Sprite _original;
        private Sprite _hero;

        [SetUp]
        public void SetUp()
        {
            _tex = new Texture2D(2, 2);
            _original = Sprite.Create(_tex, new Rect(0, 0, 2, 2), Vector2.zero);
            _hero = Sprite.Create(_tex, new Rect(0, 0, 1, 1), Vector2.zero);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_original);
            Object.DestroyImmediate(_hero);
            Object.DestroyImmediate(_tex);
        }

        [Test]
        public void ItemSpriteSwap_UsesOverrideWhenPresent() =>
            Assert.AreSame(_hero, ItemEntity.PickSprite(_original, _hero));

        [Test]
        public void ItemSpriteSwap_RestoresOriginalWhenNoOverride() =>
            Assert.AreSame(_original, ItemEntity.PickSprite(_original, null));
    }
}
