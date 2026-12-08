using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.AdsSegment
{
    public class AdsEndCardFlowTests
    {
        private GameObject _overlay;
        private bool _nativeReady;
        private int _showCount;
        private int _abortCount;
        private AdsEndCardFlow _flow;

        [SetUp]
        public void SetUp()
        {
            _overlay = new GameObject("EndCardOverlay");
            _overlay.SetActive(false);
            _nativeReady = false;
            _showCount = 0;
            _abortCount = 0;
            _flow = new AdsEndCardFlow(_overlay, () => _nativeReady, () => _showCount++, () => _abortCount++);
        }

        [TearDown]
        public void TearDown()
        {
            _flow.Dispose();
            Object.DestroyImmediate(_overlay);
        }

        [Test]
        public void Arm_NativeReady_OverlayOn()
        {
            _nativeReady = true;
            _flow.Arm();
            Assert.IsTrue(_overlay.activeSelf);
            Assert.IsTrue(_flow.IsActive);
        }

        [Test]
        public void Arm_NativeNotReady_OverlayStaysOff()
        {
            _flow.Arm();
            Assert.IsFalse(_overlay.activeSelf);
        }

        [Test]
        public void MaxClosed_NativeNotReady_EndsWithoutNative()
        {
            _nativeReady = true;
            _flow.Arm();
            _nativeReady = false; // Native expired while Max was showing
            Assert.IsFalse(_flow.TryShowAfterMax());
            Assert.AreEqual(0, _showCount);
            Assert.IsFalse(_overlay.activeSelf);
            Assert.IsFalse(_flow.IsActive);
        }

        [Test]
        public void MaxClosed_NativeReady_ShowsNative()
        {
            _flow.Arm();
            _nativeReady = true; // loaded while Max was showing
            Assert.IsTrue(_flow.TryShowAfterMax());
            Assert.AreEqual(1, _showCount);
            Assert.IsTrue(_overlay.activeSelf);
        }

        [Test]
        public void NotArmed_TryShowAfterMax_DoesNothing()
        {
            _nativeReady = true;
            Assert.IsFalse(_flow.TryShowAfterMax());
            Assert.AreEqual(0, _showCount);
        }

        [Test]
        public void NativeNeverOpens_AbortsAfterTimeout()
        {
            _nativeReady = true;
            _flow.Arm();
            _flow.TryShowAfterMax();

            _flow.Tick(AdsEndCardFlow.OpenTimeoutSec - 0.1f);
            Assert.AreEqual(0, _abortCount);

            _flow.Tick(0.2f);
            Assert.AreEqual(1, _abortCount);
            Assert.IsFalse(_overlay.activeSelf);
            Assert.IsFalse(_flow.IsActive);

            _flow.Tick(5f);
            Assert.AreEqual(1, _abortCount, "abort only once");
        }

        [Test]
        public void NativeOpened_NoTimeout_FinishTurnsOverlayOff()
        {
            _nativeReady = true;
            _flow.Arm();
            _flow.TryShowAfterMax();
            _flow.NotifyNativeOpened();

            _flow.Tick(10f);
            Assert.AreEqual(0, _abortCount);
            Assert.IsTrue(_overlay.activeSelf);

            _flow.NotifyNativeFinished();
            Assert.IsFalse(_overlay.activeSelf);
            Assert.IsFalse(_flow.IsActive);
        }

        [Test]
        public void MaxDisplayFailed_Cancel_NoNative()
        {
            _nativeReady = true;
            _flow.Arm();
            _flow.Cancel();
            Assert.IsFalse(_overlay.activeSelf);
            Assert.IsFalse(_flow.TryShowAfterMax());
            Assert.AreEqual(0, _showCount);
        }

        private AdsEndCardFlow CreateWithInterval(int interval)
        {
            _flow.Dispose();
            _flow = new AdsEndCardFlow(_overlay, () => _nativeReady, () => _showCount++, () => _abortCount++, () => interval);
            return _flow;
        }

        // Max mở → đóng; Native (nếu hiện) mở rồi đóng. Trả về có hiện EndCard không.
        private bool PlayAd(AdsEndCardFlow flow)
        {
            flow.Arm();
            bool shown = flow.TryShowAfterMax();
            if (shown)
            {
                flow.NotifyNativeOpened();
                flow.NotifyNativeFinished();
            }
            return shown;
        }

        [Test]
        public void Interval1_EveryTime()
        {
            var flow = CreateWithInterval(1);
            _nativeReady = true;
            Assert.IsTrue(PlayAd(flow));
            Assert.IsTrue(PlayAd(flow));
            Assert.IsTrue(PlayAd(flow));
        }

        [Test]
        public void Interval2_EndCardOnEverySecondAd()
        {
            var flow = CreateWithInterval(2);
            _nativeReady = true;
            Assert.IsFalse(PlayAd(flow));
            Assert.IsTrue(PlayAd(flow));
            Assert.IsFalse(PlayAd(flow));
            Assert.IsTrue(PlayAd(flow));
            Assert.AreEqual(2, _showCount);
        }

        [Test]
        public void DueButNotReady_KeepsCount()
        {
            var flow = CreateWithInterval(2);
            _nativeReady = true;
            Assert.IsFalse(PlayAd(flow));
            _nativeReady = false;
            Assert.IsFalse(PlayAd(flow));
            _nativeReady = true;
            Assert.IsTrue(PlayAd(flow), "lượt sau vẫn được EndCard");
            Assert.IsFalse(PlayAd(flow));
        }

        [Test]
        public void Cancel_DoesNotCount()
        {
            var flow = CreateWithInterval(2);
            _nativeReady = true;
            flow.Arm();
            flow.Cancel();
            Assert.AreEqual(0, flow.AdsSinceEndCard);
            Assert.IsFalse(PlayAd(flow));
            Assert.IsTrue(PlayAd(flow));
        }

        [Test]
        public void Timeout_DoesNotReset()
        {
            var flow = CreateWithInterval(2);
            _nativeReady = true;
            Assert.IsFalse(PlayAd(flow));
            flow.Arm();
            Assert.IsTrue(flow.TryShowAfterMax());
            flow.Tick(AdsEndCardFlow.OpenTimeoutSec + 0.1f);
            Assert.AreEqual(1, _abortCount);
            Assert.IsTrue(PlayAd(flow), "Native không mở → lượt sau thử lại");
        }

        [Test]
        public void Arm_NotDue_OverlayOff()
        {
            var flow = CreateWithInterval(2);
            _nativeReady = true;
            flow.Arm();
            Assert.IsFalse(_overlay.activeSelf);
            Assert.IsFalse(flow.TryShowAfterMax());

            flow.Arm();
            Assert.IsTrue(_overlay.activeSelf);
        }

        [Test]
        public void CountAdWithoutEndCard_Counts()
        {
            var flow = CreateWithInterval(2);
            _nativeReady = true;
            flow.CountAdWithoutEndCard();
            Assert.AreEqual(1, flow.AdsSinceEndCard);
            Assert.IsTrue(PlayAd(flow));
            Assert.AreEqual(0, flow.AdsSinceEndCard);
        }

        [Test]
        public void IntervalBelowOne_TreatedAsOne()
        {
            var flow = CreateWithInterval(0);
            _nativeReady = true;
            Assert.IsTrue(PlayAd(flow));
            Assert.IsTrue(PlayAd(flow));
        }

        [Test]
        public void NullOverlay_StillRuns()
        {
            var flow = new AdsEndCardFlow(null, () => true, () => _showCount++, () => _abortCount++);
            flow.Arm();
            Assert.IsTrue(flow.TryShowAfterMax());
            flow.Tick(AdsEndCardFlow.OpenTimeoutSec + 1f);
            Assert.AreEqual(1, _abortCount);
        }
    }
}
