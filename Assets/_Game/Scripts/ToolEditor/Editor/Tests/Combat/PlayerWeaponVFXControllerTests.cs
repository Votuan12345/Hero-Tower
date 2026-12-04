using System.Collections.Generic;
using System.Threading;
using HeroTower.Entities;
using HeroTower.Player;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Combat
{
    public class PlayerWeaponVFXControllerTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
                if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        [Test]
        public void SwapCombatVFX_SpawnsTrapReleaseVfx_AndReleasePlaysIt()
        {
            var slot = Track(new GameObject("Slot")).transform;
            var prefab = Track(new GameObject("TrapMuzzle"));
            var step = new WeaponAttackStep
            {
                animationName = "shoot",
                releaseVfxEvents = new List<WeaponAttackVFXEvent> { new() { vfxPrefab = prefab } }
            };
            var weapon = Track(ScriptableObject.CreateInstance<WeaponDataSO>());
            weapon.attackTrap = new WeaponAttackSequence { steps = new List<WeaponAttackStep> { step } };

            var ctrl = new PlayerWeaponVFXController(slot);
            ctrl.SwapCombatVFX(weapon);

            Assert.AreEqual(1, slot.childCount);
            var instance = slot.GetChild(0).gameObject;
            Assert.IsFalse(instance.activeSelf);

            ctrl.PlayReleaseVFX(step, false, CancellationToken.None);

            Assert.IsTrue(instance.activeSelf);
        }

        [Test]
        public void EstimateLifetime_UsesLongestEmittingActiveChild()
        {
            var root = Track(new GameObject("Root"));
            var rootPs = root.AddComponent<ParticleSystem>();
            var rootMain = rootPs.main; rootMain.startLifetime = 5f;
            var rootEmission = rootPs.emission; rootEmission.enabled = false;

            var a = new GameObject("A"); a.transform.SetParent(root.transform);
            var aMain = a.AddComponent<ParticleSystem>().main; aMain.startDelay = 0.2f; aMain.startLifetime = 0.3f;

            var off = new GameObject("Off"); off.transform.SetParent(root.transform);
            var offMain = off.AddComponent<ParticleSystem>().main; offMain.startLifetime = 9f;
            off.SetActive(false);

            Assert.AreEqual(0.5f, WorldVfxPool.EstimateLifetime(root), 1e-4f);
            Assert.AreEqual(0f, WorldVfxPool.EstimateLifetime(null));
        }
    }
}
