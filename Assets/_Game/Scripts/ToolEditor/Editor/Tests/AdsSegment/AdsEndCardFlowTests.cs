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
