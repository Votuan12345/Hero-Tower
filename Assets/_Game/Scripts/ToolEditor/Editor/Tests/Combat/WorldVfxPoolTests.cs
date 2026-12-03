using System.Collections.Generic;
using System.Reflection;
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
            _pool.Dispose();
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
        public void FirstSpawn_EnablesCloneOnceAtRequestedPosition()
        {
            var originalProbe = _prefab.AddComponent<WorldVfxPoolEnableProbe>();
            Assert.IsTrue(originalProbe != null, "Could not attach the OnEnable probe to the source GameObject.");
            Assert.AreEqual(1, originalProbe.EnableCount);
            var position = new Vector3(3f, 4f, 0f);

            var instance = _pool.Spawn(_prefab, position);
            Assert.IsTrue(instance != null, "The pool did not spawn a clone.");
            var probe = instance.GetComponent<WorldVfxPoolEnableProbe>();

            Assert.IsTrue(probe != null, "The clone is missing the OnEnable probe.");
            Assert.AreEqual(1, probe.EnableCount);
            Assert.AreEqual(position, probe.FirstEnabledPosition);
        }

        [Test]
        public void Release_DeactivatesAndResetsTransform()
        {
            var a = _pool.Spawn(_prefab, new Vector3(3f, 4f, 0f), 2.5f);
            a.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            _pool.Release(a);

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
            _pool.Release(a);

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
            _pool.Release(a);
            _pool.Release(a);

            Assert.AreEqual(1, _pool.CountFree(_prefab));
        }

        [Test]
        public void DestroyedFreeInstance_IsSkipped_AndNewOneCreated()
        {
            var a = _pool.Spawn(_prefab, Vector3.zero);
            _pool.Release(a);
            Object.DestroyImmediate(a);

            var b = _pool.Spawn(_prefab, Vector3.zero);

            Assert.IsTrue(b != null);
            Assert.IsTrue(b.activeSelf);
        }

        [Test]
        public void DestroyedRoot_IsRecreated()
        {
            var a = _pool.Spawn(_prefab, Vector3.zero);
            _pool.Release(a);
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

            _pool.Release(a);
            var b = _pool.Spawn(_prefab, Vector3.zero);

            Assert.IsTrue(b != null);
            Assert.AreEqual(1, _pool.CountActive);
        }

        [Test]
        public void Release_ReturnsEachInstanceToItsOriginalPrefab()
        {
            var otherPrefab = Track(new GameObject("OtherVfxPrefab"));
            var first = _pool.Spawn(_prefab, Vector3.zero);
            var second = _pool.Spawn(otherPrefab, Vector3.one);

            _pool.Release(first);
            _pool.Release(second);

            Assert.AreSame(first, _pool.Spawn(_prefab, Vector3.one));
            Assert.AreSame(second, _pool.Spawn(otherPrefab, Vector3.zero));
        }

        [Test]
        public void Dispose_IgnoresLateReleaseAndPreventsNewSpawns()
        {
            var instance = _pool.Spawn(_prefab, Vector3.zero);

            _pool.Dispose();
            _pool.Release(instance);
            _pool.Dispose();

            Assert.AreEqual(0, _pool.CountActive);
            Assert.AreEqual(0, _pool.CountFree(_prefab));
            Assert.IsNull(_pool.Spawn(_prefab, Vector3.one));
        }

        [Test]
        public void PlayerOnDestroy_CleansUpActiveAndFreeGroundHitVfx()
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var player = Track(new GameObject("VfxPoolTestPlayer")).AddComponent<PlayerController>();
            var stateMachine = new PlayerStateMachine(player);
            typeof(PlayerController).GetProperty(nameof(PlayerController.StateMachine)).SetValue(player, stateMachine);
            var poolField = typeof(PlayerAttackState).GetField("_groundHitVfxPool", privateInstance);
            using var pool = (WorldVfxPool)poolField.GetValue(stateMachine.AttackState);
            var active = pool.Spawn(_prefab, Vector3.zero);
            var free = pool.Spawn(_prefab, Vector3.one);
            pool.Release(free);
            var root = active.transform.parent.gameObject;

            typeof(PlayerController).GetMethod("OnDestroy", privateInstance).Invoke(player, null);

            Assert.IsTrue(root == null);
            Assert.IsTrue(active == null);
            Assert.IsTrue(free == null);
        }
    }
}
