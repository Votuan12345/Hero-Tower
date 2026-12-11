using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Hero;
using HeroTower.Player;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class HeroFlightLiftEventTests
    {
        private const float FlyHeight = 1.2f;

        private GameObject _go;
        private PlayerSpineAnimator _animator;
        private List<float> _events;

        private static HeroLocomotionTable WingsTable() => new(new List<HeroLocomotionEntry>
        {
            new() { anyClothes = true, anyWeapon = true, idle = "idle", moves = new List<string> { "move" } },
            new() { anyClothes = false, clothes = ClothesType.Armor, anyWeapon = true, idle = "idle",
                moves = new List<string> { "fly" }, flyHeight = FlyHeight, flyAnimLift = 1.5f, takeOffLandDuration = 0.25f }
        });

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("FlightLiftTest");
            _animator = _go.AddComponent<PlayerSpineAnimator>();
            _animator.SetLocomotion(WingsTable());
            _events = new List<float>();
            _animator.VisualLiftChanged += _events.Add;
        }

        [TearDown]
        public void TearDown()
        {
            DOTween.KillAll();
            Object.DestroyImmediate(_go);
        }

        private void EquipWings() => _animator.RefreshLocomotion(ClothesType.Armor, WeaponType.Sword);

        private void FlyUp()
        {
            EquipWings();
            _animator.PlayMove();
            DOTween.CompleteAll();
        }

        private float LastEvent => _events.Count > 0 ? _events[^1] : float.NaN;

        [Test]
        public void TakeOff_RaisesLiftUpToFlyHeight()
        {
            FlyUp();

            Assert.IsTrue(_animator.IsAirborne);
            Assert.AreEqual(FlyHeight, _animator.VisualLift, 1e-4f);
            Assert.AreEqual(FlyHeight, LastEvent, 1e-4f);
        }

        [Test]
        public void TakeOffStart_DoesNotJumpBeforeTween()
        {
            EquipWings();
            _animator.PlayMove();

            Assert.IsTrue(_animator.IsAirborne);
            Assert.AreEqual(0f, _animator.VisualLift, 1e-4f);
            CollectionAssert.IsEmpty(_events);
        }

        [Test]
        public void Landing_ReturnsLiftToZero()
        {
            FlyUp();
            _animator.PlayIdle();
            DOTween.CompleteAll();

            Assert.IsFalse(_animator.IsAirborne);
            Assert.AreEqual(0f, _animator.VisualLift, 1e-4f);
            Assert.AreEqual(0f, LastEvent, 1e-4f);
        }

        [Test]
        public void FinishLandingNow_ReturnsLiftToZero()
        {
            FlyUp();
            _animator.PlayIdle();
            _animator.FinishLandingNow();

            Assert.IsFalse(_animator.IsAirborne);
            Assert.AreEqual(0f, LastEvent, 1e-4f);
        }

        [Test]
        public void ResetForReuse_WhileFlying_DropsLiftImmediately()
        {
            FlyUp();
            _animator.ResetForReuse();

            Assert.IsFalse(_animator.IsAirborne);
            Assert.AreEqual(0f, _animator.VisualLift, 1e-4f);
            Assert.AreEqual(0f, LastEvent, 1e-4f);
        }

        [Test]
        public void ResetForReuse_WhileFlying_LateLandingTweenDoesNotRaiseAgain()
        {
            FlyUp();
            _animator.ResetForReuse();
            var count = _events.Count;
            DOTween.CompleteAll();

            Assert.AreEqual(count, _events.Count);
            Assert.AreEqual(0f, _animator.VisualLift, 1e-4f);
        }

        [Test]
        public void ResetForReuse_WhileTakingOff_DropsLiftImmediately()
        {
            EquipWings();
            _animator.PlayMove();
            _animator.ResetForReuse();
            DOTween.CompleteAll();

            Assert.IsFalse(_animator.IsAirborne);
            Assert.AreEqual(0f, _animator.VisualLift, 1e-4f);
        }

        [Test]
        public void SwitchToWalkingOutfit_WhileFlying_DropsLift()
        {
            FlyUp();
            _animator.RefreshLocomotion(ClothesType.Original, WeaponType.Sword);

            Assert.IsFalse(_animator.IsAirborne);
            Assert.AreEqual(0f, LastEvent, 1e-4f);
        }

        [Test]
        public void SetLocomotion_WhileFlying_DropsLift()
        {
            FlyUp();
            _animator.SetLocomotion(WingsTable());

            Assert.IsFalse(_animator.IsAirborne);
            Assert.AreEqual(0f, LastEvent, 1e-4f);
        }

        [Test]
        public void Dispose_WhileFlying_DropsLift()
        {
            FlyUp();
            _animator.Dispose();

            Assert.AreEqual(0f, LastEvent, 1e-4f);
        }

        // Không gọi CompleteAll: ngoài Play mode DOTween không kill được tween hạ cánh nên CompleteAll vẫn chạy nó.
        [Test]
        public void TakeOffAgain_WhileLanding_ContinuesFromCurrentHeight()
        {
            FlyUp();
            _animator.PlayIdle();
            _animator.PlayMove();

            Assert.IsTrue(_animator.IsAirborne);
            Assert.AreEqual(FlyHeight, _animator.VisualLift, 1e-4f);
            Assert.AreEqual(FlyHeight, LastEvent, 1e-4f);
            CollectionAssert.DoesNotContain(_events, 0f);
        }

        [Test]
        public void WalkingOutfit_NeverRaisesEvent()
        {
            _animator.RefreshLocomotion(ClothesType.Original, WeaponType.Sword);
            _animator.PlayMove();
            DOTween.CompleteAll();
            _animator.PlayIdle();
            _animator.ResetForReuse();

            CollectionAssert.IsEmpty(_events);
            Assert.AreEqual(0f, _animator.VisualLift, 1e-4f);
        }

        [Test]
        public void ResetWhileGrounded_DoesNotSpamEvents()
        {
            EquipWings();
            _animator.ResetForReuse();
            _animator.ResetForReuse();

            CollectionAssert.IsEmpty(_events);
        }
    }
}
