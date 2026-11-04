using System;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Level;
using NUnit.Framework;

namespace HeroTower.Tests.Level
{
    public class LevelTimerTests
    {
        private int _changedCount;
        private readonly Action<LevelTimerChangedEvent> _onChanged;

        public LevelTimerTests()
        {
            _onChanged = _ => _changedCount++;
        }

        [SetUp]
        public void SetUp()
        {
            _changedCount = 0;
            EventBus<LevelTimerChangedEvent>.Subscribe(_onChanged);
        }

        [TearDown]
        public void TearDown() => EventBus<LevelTimerChangedEvent>.Unsubscribe(_onChanged);

        [Test]
        public void Start_Running_RemainingSet()
        {
            var t = new LevelTimer();
            t.Start(10f);
            Assert.AreEqual(LevelTimerState.Running, t.State);
            Assert.AreEqual(10f, t.Remaining);
            Assert.IsTrue(t.IsRunning);
        }

        [Test]
        public void Start_ZeroOrNegative_Stopped()
        {
            var t = new LevelTimer();
            t.Start(0f);
            Assert.AreEqual(LevelTimerState.Stopped, t.State);
            t.Start(-5f);
            Assert.AreEqual(LevelTimerState.Stopped, t.State);
        }

        [Test]
        public void Tick_CountsDown()
        {
            var t = new LevelTimer();
            t.Start(10f);
            t.Tick(2.5f);
            Assert.AreEqual(7.5f, t.Remaining, 1e-4f);
        }

        [Test]
        public void Tick_PastZero_ExpiresOnce()
        {
            var t = new LevelTimer();
            int expired = 0;
            t.Expired += () => expired++;

            t.Start(10f);
            t.Tick(100f);
            t.Tick(1f);

            Assert.AreEqual(0f, t.Remaining);
            Assert.AreEqual(LevelTimerState.Expired, t.State);
            Assert.IsFalse(t.IsRunning);
            Assert.AreEqual(1, expired);
        }

        [Test]
        public void Start_WhileRunning_ResetsRemaining()
        {
            var t = new LevelTimer();
            t.Start(10f);
            t.Tick(8f);
            t.Start(60f);
            Assert.AreEqual(60f, t.Remaining);
            Assert.AreEqual(LevelTimerState.Running, t.State);
        }

        [Test]
        public void Pause_TickDoesNotCount_ResumeContinues()
        {
            var t = new LevelTimer();
            t.Start(10f);
            t.Pause();
            t.Tick(5f);
            Assert.AreEqual(10f, t.Remaining);
            Assert.AreEqual(LevelTimerState.Paused, t.State);
            Assert.IsTrue(t.IsRunning);

            t.Resume();
            t.Tick(5f);
            Assert.AreEqual(5f, t.Remaining, 1e-4f);
        }

        [Test]
        public void Tick_WhenStoppedOrExpired_NoChangeNoEvent()
        {
            var t = new LevelTimer();
            t.Tick(1f);
            Assert.AreEqual(0, _changedCount);

            t.Start(1f);
            t.Tick(2f);
            int afterExpire = _changedCount;
            t.Tick(1f);
            Assert.AreEqual(afterExpire, _changedCount);
        }

        [Test]
        public void EnsureAtLeast_Stopped_StartsMin()
        {
            var t = new LevelTimer();
            t.EnsureAtLeast(30f);
            Assert.AreEqual(30f, t.Remaining);
            Assert.AreEqual(LevelTimerState.Running, t.State);
        }

        [Test]
        public void EnsureAtLeast_RemainingBelowMin_RestartsMin()
        {
            var t = new LevelTimer();
            t.Start(10f);
            t.Pause();
            t.EnsureAtLeast(30f);
            Assert.AreEqual(30f, t.Remaining);
            Assert.AreEqual(LevelTimerState.Running, t.State);
        }

        [Test]
        public void EnsureAtLeast_RemainingAboveMin_ResumesKeepsRemaining()
        {
            var t = new LevelTimer();
            t.Start(100f);
            t.Pause();
            t.EnsureAtLeast(30f);
            Assert.AreEqual(100f, t.Remaining);
            Assert.AreEqual(LevelTimerState.Running, t.State);
        }

        [Test]
        public void ChangedEvent_OnlyWhenDisplaySecondChanges()
        {
            var t = new LevelTimer();
            t.Start(10f);
            Assert.AreEqual(1, _changedCount);

            t.Tick(0.3f); t.Tick(0.3f); t.Tick(0.3f);
            Assert.AreEqual(1, _changedCount);

            t.Tick(0.2f);
            Assert.AreEqual(2, _changedCount);
        }
    }
}
