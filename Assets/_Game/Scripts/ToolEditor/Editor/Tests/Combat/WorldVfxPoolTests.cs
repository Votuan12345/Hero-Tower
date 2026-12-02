using System.Collections.Generic;
using HeroTower.Player;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Combat
{
    public class WorldVfxPoolTests
    {
        private const string RootName = "WorldVfxPoolTestsRoot";
        private readonly List<GameObject> _created = new();
        private GameObject _prefab;
        private WorldVfxPool _pool;

        [SetUp]
        public void SetUp()
        {
            _prefab = Track(new GameObject("VfxPrefab"));
            _prefab.AddComponent<ParticleSystem>();
            _prefab.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            _prefab.transform.localScale = new Vector3(2f, 2f, 2f);
            _pool = new WorldVfxPool(RootName);
        }

        [TearDown]
        public void TearDown()
        {
            var root = GameObject.Find(RootName);
            if (root != null) Object.DestroyImmediate(root);
            foreach (var go in _created)
                if (go != null) Object.DestroyImmediate(go);
            _created.Clear();
        }

        private GameObject Track(GameObject go)
        {
            _created.Add(go);
            return go;
        }

        [Test]
        public void Spawn_SetsPositionRotationAndScaledPrefabScale()
        {
            var a = _pool.Spawn(_prefab, new Vector3(3f, 4f, 0f), 1.5f);

            Assert.IsTrue(a.activeSelf);
            Assert.AreEqual(new Vector3(3f, 4f, 0f), a.transform.position);
            Assert.AreEqual(new Vector3(3f, 3f, 3f), a.transform.localScale);
            Assert.That(Quaternion.Angle(_prefab.transform.localRotation, a.transform.localRotation), Is.LessThan(0.01f));
        }

        [Test]
        public void Release_DeactivatesAndResetsTransform()
        {
            var a = _pool.Spawn(_prefab, new Vector3(3f, 4f, 0f), 2.5f);
            a.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            _pool.Release(_prefab, a);

            Assert.IsFalse(a.activeSelf);
            Assert.AreEqual(Vector3.zero, a.transform.localPosition);
            Assert.AreEqual(_prefab.transform.localScale, a.transform.localScale);
            Assert.That(Quaternion.Angle(_prefab.transform.localRotation, a.transform.localRotation), Is.LessThan(0.01f));
            Assert.AreEqual(1, _pool.CountFree(_prefab));
            Assert.AreEqual(0, _pool.CountActive);
        }

        [Test]
        public void SpawnAfterRelease_ReusesSameInstance_WithFreshTransform()
        {
            var a = _pool.Spawn(_prefab, new Vector3(1f, 1f, 0f), 2.5f);
            _pool.Release(_prefab, a);

            var b = _pool.Spawn(_prefab, new Vector3(-5f, 2f, 0f), 1f);

            Assert.AreSame(a, b);
            Assert.AreEqual(new Vector3(-5f, 2f, 0f), b.transform.position);
            Assert.AreEqual(_prefab.transform.localScale, b.transform.localScale);
            Assert.AreEqual(0, _pool.CountFree(_prefab));
        }

        [Test]
        public void TwoActiveSpawns_AreDistinctInstances()
        {
            var a = _pool.Spawn(_prefab, Vector3.zero);
            var b = _pool.Spawn(_prefab, Vector3.one);

            Assert.AreNotSame(a, b);
            Assert.AreEqual(2, _pool.CountActive);
        }

        [Test]
        public void ReleaseTwice_IsIgnored()
        {
            var a = _pool.Spawn(_prefab, Vector3.zero);
            _pool.Release(_prefab, a);
            _pool.Release(_prefab, a);

            Assert.AreEqual(1, _pool.CountFree(_prefab));
        }

        [Test]
        public void DestroyedFreeInstance_IsSkipped_AndNewOneCreated()
        {
            var a = _pool.Spawn(_prefab, Vector3.zero);
            _pool.Release(_prefab, a);
            Object.DestroyImmediate(a);

            var b = _pool.Spawn(_prefab, Vector3.zero);

            Assert.IsTrue(b != null);
            Assert.IsTrue(b.activeSelf);
        }

        [Test]
        public void DestroyedRoot_IsRecreated()
        {
            var a = _pool.Spawn(_prefab, Vector3.zero);
            _pool.Release(_prefab, a);
            Object.DestroyImmediate(GameObject.Find(RootName));

            var b = _pool.Spawn(_prefab, new Vector3(2f, 0f, 0f));

            Assert.IsTrue(b != null);
            Assert.IsNotNull(b.transform.parent);
            Assert.AreEqual(RootName, b.transform.parent.name);
            Assert.AreEqual(new Vector3(2f, 0f, 0f), b.transform.position);
        }

        [Test]
        public void ActiveInstanceDestroyedBeforeRelease_DoesNotBreakPool()
        {
            var a = _pool.Spawn(_prefab, Vector3.zero);
            Object.DestroyImmediate(a);

            _pool.Release(_prefab, a);
            var b = _pool.Spawn(_prefab, Vector3.zero);

            Assert.IsTrue(b != null);
            Assert.AreEqual(1, _pool.CountActive);
        }
    }
}
