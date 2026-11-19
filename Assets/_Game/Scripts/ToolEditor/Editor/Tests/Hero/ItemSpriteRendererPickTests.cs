using HeroTower.Entities;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class ItemSpriteRendererPickTests
    {
        private GameObject _model;

        [SetUp]
        public void SetUp() => _model = new GameObject("Model", typeof(SpriteRenderer));

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_model);

        [Test]
        public void PickRenderer_ModelRenderer_Returned()
        {
            var renderer = _model.GetComponent<SpriteRenderer>();
            Assert.AreSame(renderer, ItemEntity.PickItemSpriteRenderer(_model.transform, null));
        }

        [Test]
        public void PickRenderer_SameAsAdsRenderer_ReturnsNull()
        {
            var renderer = _model.GetComponent<SpriteRenderer>();
            Assert.IsNull(ItemEntity.PickItemSpriteRenderer(_model.transform, renderer));
        }

        [Test]
        public void PickRenderer_NoModel_ReturnsNull() =>
            Assert.IsNull(ItemEntity.PickItemSpriteRenderer(null, null));
    }
}
