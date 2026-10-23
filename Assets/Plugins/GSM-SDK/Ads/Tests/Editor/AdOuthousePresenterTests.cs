using NUnit.Framework;
using GSM.Ads.AdOuthouse;
using System;

namespace GSM.Ads.Tests
{
    public class MockAdOuthouseView : IAdOuthouseView
    {
    }

    [TestFixture]
    public class AdOuthousePresenterTests
    {
        private MockAdOuthouseView _mockView;
        private AdOuthouseModel _model;
        private AdOuthousePresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            _mockView = new MockAdOuthouseView();
            _model = new AdOuthouseModel();
            _presenter = new AdOuthousePresenter(_mockView, _model);
        }

        [Test]
        public void AddAdOutHouseController_AddsToModel()
        {
            var mockController = new MockAdsInterface();
            _presenter.AddAdOutHouseController(mockController);

            Assert.That(_model.GetOutHouseControllers().Count, Is.EqualTo(1));
            Assert.That(_model.GetOutHouseControllers()[0], Is.EqualTo(mockController));
        }

        [Test]
        public void IsVideoRewardAdsReady_NoControllers_ReturnsFalse()
        {
            Assert.That(_presenter.IsVideoRewardAdsReady(), Is.False);
        }

        [Test]
        public void IsVideoRewardAdsReady_WithReadyController_ReturnsTrue()
        {
            var mockController = new MockAdsInterface { IsVideoReady = true };
            _presenter.AddAdOutHouseController(mockController);

            Assert.That(_presenter.IsVideoRewardAdsReady(), Is.True);
        }

        [Test]
        public void ShowVideoAds_WhenReady_CallsShowAndReturnsTrue()
        {
            var mockController = new MockAdsInterface { IsVideoReady = true };
            _presenter.AddAdOutHouseController(mockController);

            bool rewardEarned = false;
            bool closed = false;

            bool result = _presenter.ShowVideoAds(() => rewardEarned = true, () => closed = true);

            Assert.That(result, Is.True);
            Assert.That(mockController.videoShown, Is.True);
            Assert.That(rewardEarned, Is.True);
            Assert.That(closed, Is.True);
        }

        [Test]
        public void ShowVideoAds_WithException_ReturnsFalse()
        {
            var mockController = new MockAdsInterface { IsVideoReady = true, throwExceptionOnShowVideo = true };
            _presenter.AddAdOutHouseController(mockController);

            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, new System.Text.RegularExpressions.Regex(".*ShowVideoAds Exception.*"));
            bool result = _presenter.ShowVideoAds(null, null);

            Assert.That(result, Is.False);
        }

        [Test]
        public void IsInterstitialAdsReady_WithReadyController_ReturnsTrue()
        {
            var mockController = new MockAdsInterface { IsInterstitialReady = true };
            _presenter.AddAdOutHouseController(mockController);

            Assert.That(_presenter.IsInterstitialAdsReady(), Is.True);
        }

        [Test]
        public void ShowInterstitial_WhenReady_CallsShowAndReturnsTrue()
        {
            var mockController = new MockAdsInterface { IsInterstitialReady = true };
            _presenter.AddAdOutHouseController(mockController);

            bool showCompleted = false;
            bool closed = false;

            bool result = _presenter.ShowInterstitial(() => showCompleted = true, () => closed = true);

            Assert.That(result, Is.True);
            Assert.That(mockController.interstitialShown, Is.True);
            Assert.That(showCompleted, Is.True);
            Assert.That(closed, Is.True);
        }

        [Test]
        public void ShowInterstitial_WithShowException_ReturnsFalse()
        {
            var mockController = new MockAdsInterface { IsInterstitialReady = true, throwExceptionOnShowInterstitial = true };
            _presenter.AddAdOutHouseController(mockController);

            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, new System.Text.RegularExpressions.Regex(".*Show SDK.*"));
            bool result = _presenter.ShowInterstitial(null, null);

            Assert.That(result, Is.False);
        }
    }
}
