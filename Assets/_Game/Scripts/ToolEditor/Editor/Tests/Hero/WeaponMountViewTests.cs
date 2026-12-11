using HeroTower.Hero;
using HeroTower.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    // EditMode không gọi Awake khi AddComponent: giống mount được Instantiate dưới hero đang inactive rồi Bind ngay.
    public class WeaponMountViewTests
    {
        private GameObject _root;
        private GameObject _animatorGo;
        private Transform _visual;
        private WeaponMountView _view;
        private PlayerSpineAnimator _animator;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Mount");
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(_root.transform, false);
            _visual.localPosition = new Vector3(0f, -0.3f, 0f);
            _visual.localScale = new Vector3(1.5f, 1.5f, 1f);
            _view = _root.AddComponent<WeaponMountView>();

            var so = new SerializedObject(_view);
            so.FindProperty("visual").objectReferenceValue = _visual;
            so.FindProperty("visualScale").floatValue = 2f;
            so.ApplyModifiedPropertiesWithoutUndo();

            _animatorGo = new GameObject("Animator");
            _animator = _animatorGo.AddComponent<PlayerSpineAnimator>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_animatorGo);
        }

        [Test]
        public void BindBeforeAwake_KeepsPrefabScale()
        {
            _view.Bind(_animator);

            Assert.AreEqual(new Vector3(3f, 3f, 2f), _visual.localScale);
            Assert.IsTrue(_visual.gameObject.activeSelf);
        }

        [Test]
        public void BindBeforeAwake_ThenRebind_DoesNotCaptureBrokenScale()
        {
            _view.Bind(_animator);
            _view.Bind(_animator);

            Assert.AreEqual(new Vector3(3f, 3f, 2f), _visual.localScale);
        }
    }
}
