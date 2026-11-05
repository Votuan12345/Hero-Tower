using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Level;
using NUnit.Framework;

namespace HeroTower.Tests.Level
{
    public class GameplayHudGateTests
    {
        private int _changedCount;
        private GameplayHudState _lastState;
        private readonly Action<GameplayHudStateChangedEvent> _onChanged;

        public GameplayHudGateTests()
        {
            _onChanged = evt =>
            {
                _changedCount++;
                _lastState = evt.State;
            };
        }

        [SetUp]
        public void SetUp()
        {
            _changedCount = 0;
            _lastState = default;
            EventBus<GameplayHudStateChangedEvent>.Subscribe(_onChanged);
        }

        [TearDown]
        public void TearDown() => EventBus<GameplayHudStateChangedEvent>.Unsubscribe(_onChanged);

        private static void AssertAllOpen(GameplayHudState s)
        {
            Assert.IsTrue(s.HudInputEnabled);
            Assert.IsTrue(s.RelicTabInteractable);
            Assert.IsTrue(s.BoosterBarEnabled);
            Assert.IsTrue(s.SwordAvailable);
            Assert.IsTrue(s.GodBlessingAvailable);
        }

        [Test]
        public void Default_AllOpen()
        {
            var g = new GameplayHudGate();
            AssertAllOpen(g.State);
            Assert.AreEqual(HudLockReason.None, g.ActiveLocks);
        }

        [TestCase(HudLockReason.LevelLoading)]
        [TestCase(HudLockReason.PreGameplay)]
        [TestCase(HudLockReason.Tutorial)]
        [TestCase(HudLockReason.LevelEnd)]
        public void HudInputReasons_LockOnlyHudInput(HudLockReason r)
        {
            var g = new GameplayHudGate();
            g.Lock(r);
            Assert.IsFalse(g.State.HudInputEnabled);
            Assert.IsTrue(g.State.RelicTabInteractable);
            Assert.IsTrue(g.State.BoosterBarEnabled);
        }

        [Test]
        public void GameplayNotReady_LocksOnlyRelicTab()
        {
            var g = new GameplayHudGate();
            g.Lock(HudLockReason.GameplayNotReady);
            Assert.IsTrue(g.State.HudInputEnabled);
            Assert.IsFalse(g.State.RelicTabInteractable);
            Assert.IsTrue(g.State.BoosterBarEnabled);
        }

        [TestCase(HudLockReason.TimeUp)]
        [TestCase(HudLockReason.RelicSword)]
        public void BoosterReasons_LockOnlyBoosterBar(HudLockReason r)
        {
            var g = new GameplayHudGate();
            g.Lock(r);
            Assert.IsTrue(g.State.HudInputEnabled);
            Assert.IsTrue(g.State.RelicTabInteractable);
            Assert.IsFalse(g.State.BoosterBarEnabled);
        }

        [Test]
        public void UnlockTutorial_WhileLevelEnd_StaysLocked()
        {
            var g = new GameplayHudGate();
            g.Lock(HudLockReason.LevelEnd);
            g.Lock(HudLockReason.Tutorial);

            g.Unlock(HudLockReason.Tutorial);
            Assert.IsFalse(g.State.HudInputEnabled);

            g.Unlock(HudLockReason.LevelEnd);
            Assert.IsTrue(g.State.HudInputEnabled);
        }

        [Test]
        public void UnlockRelicSword_WhileTimeUp_BoosterStaysLocked()
        {
            var g = new GameplayHudGate();
            g.Lock(HudLockReason.TimeUp);
            g.Lock(HudLockReason.RelicSword);

            g.Unlock(HudLockReason.RelicSword);
            Assert.IsFalse(g.State.BoosterBarEnabled);

            g.Unlock(HudLockReason.TimeUp);
            Assert.IsTrue(g.State.BoosterBarEnabled);
        }

        [Test]
        public void Unlock_NotLocked_NoEventNoChange()
        {
            var g = new GameplayHudGate();
            g.Unlock(HudLockReason.Tutorial);
            Assert.AreEqual(0, _changedCount);
            AssertAllOpen(g.State);
        }

        [Test]
        public void Lock_Twice_RaisesOnce()
        {
            var g = new GameplayHudGate();
            g.Lock(HudLockReason.LevelEnd);
            g.Lock(HudLockReason.LevelEnd);
            Assert.AreEqual(1, _changedCount);
            Assert.IsFalse(_lastState.HudInputEnabled);
        }

        [Test]
        public void Lock_SecondReasonSameOutput_NoExtraEvent()
        {
            var g = new GameplayHudGate();
            g.Lock(HudLockReason.LevelEnd);
            g.Lock(HudLockReason.Tutorial);
            Assert.AreEqual(1, _changedCount);
        }

        [Test]
        public void Lock_CombinedFlags_UnlockPartial()
        {
            var g = new GameplayHudGate();
            g.Lock(HudLockReason.LevelLoading | HudLockReason.GameplayNotReady);
            g.Unlock(HudLockReason.LevelLoading);
            Assert.IsTrue(g.State.HudInputEnabled);
            Assert.IsFalse(g.State.RelicTabInteractable);
        }

        [Test]
        public void ResetAll_ClearsEveryReason()
        {
            var g = new GameplayHudGate();
            g.Lock(HudLockReason.LevelLoading | HudLockReason.GameplayNotReady | HudLockReason.PreGameplay
                   | HudLockReason.Tutorial | HudLockReason.LevelEnd | HudLockReason.TimeUp | HudLockReason.RelicSword);
            g.SetBoosterAvailability(false, false);

            g.ResetAll();

            AssertAllOpen(g.State);
            Assert.AreEqual(HudLockReason.None, g.ActiveLocks);
            AssertAllOpen(_lastState);
        }

        [Test]
        public void SetBoosterAvailability_RaisesWithValues()
        {
            var g = new GameplayHudGate();
            g.SetBoosterAvailability(false, true);
            Assert.AreEqual(1, _changedCount);
            Assert.IsFalse(_lastState.SwordAvailable);
            Assert.IsTrue(_lastState.GodBlessingAvailable);

            g.SetBoosterAvailability(false, true);
            Assert.AreEqual(1, _changedCount);
        }

        [Test]
        public void BoosterAvailability_IndependentOfBoosterLock()
        {
            var g = new GameplayHudGate();
            g.Lock(HudLockReason.TimeUp);
            Assert.IsTrue(g.State.SwordAvailable);
            Assert.IsTrue(g.State.GodBlessingAvailable);
            Assert.IsFalse(g.State.BoosterBarEnabled);
        }

        [Test]
        public void NoPresenter_LayoutCallsAreSafe()
        {
            var g = new GameplayHudGate();
            Assert.DoesNotThrow(() => g.ShowHiddenLayout());
            Assert.DoesNotThrow(() => g.ShowIntroLayout());
            var task = g.ShowGameplayLayoutAsync(true, CancellationToken.None);
            Assert.AreEqual(UniTaskStatus.Succeeded, task.Status);
        }

        [Test]
        public void Presenter_ForwardsCalls()
        {
            var g = new GameplayHudGate();
            var p = new FakePresenter();
            g.SetPresenter(p);

            g.ShowHiddenLayout();
            g.ShowIntroLayout();
            g.ShowGameplayLayoutAsync(true, CancellationToken.None).Forget();

            Assert.AreEqual(1, p.HiddenCount);
            Assert.AreEqual(1, p.IntroCount);
            Assert.AreEqual(1, p.GameplayCount);
            Assert.IsTrue(p.LastAnimate);
        }

        [Test]
        public void ClearPresenter_OtherInstance_Keeps()
        {
            var g = new GameplayHudGate();
            var a = new FakePresenter();
            var b = new FakePresenter();
            g.SetPresenter(a);

            g.ClearPresenter(b);
            g.ShowIntroLayout();
            Assert.AreEqual(1, a.IntroCount);

            g.ClearPresenter(a);
            g.ShowIntroLayout();
            Assert.AreEqual(1, a.IntroCount);
        }

        private class FakePresenter : IGameplayHudPresenter
        {
            public int HiddenCount;
            public int IntroCount;
            public int GameplayCount;
            public bool LastAnimate;

            public void ShowHiddenLayout() => HiddenCount++;
            public void ShowIntroLayout() => IntroCount++;

            public UniTask ShowGameplayLayoutAsync(bool animate, CancellationToken token)
            {
                GameplayCount++;
                LastAnimate = animate;
                return UniTask.CompletedTask;
            }
        }
    }
}
