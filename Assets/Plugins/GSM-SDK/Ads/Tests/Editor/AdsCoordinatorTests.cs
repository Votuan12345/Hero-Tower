using NUnit.Framework;
using UnityEngine;
using GSM.Ads.Core;
using GSM.Ads.AdInhouse;
using GSM.Ads.AdOuthouse;
using GSM.Models;
using System;

namespace GSM.Ads.Tests
{
    public class MockAdInhousePresenter : IAdInhousePresenter
    {
// ... (omitted same part for brevity in prompt, but I should use the whole block in real tool call)
        public bool isVideoReady = true;
        public bool isInterstitialReady = true;
        public bool showVideoCalled = false;
        public bool showInterstitialCalled = false;

        public event Action<GSMAdsData> OnAdClickEvent;
        public event Action<GSMAdsData> OnAdOpenedEvent;
        public event Action<GSMAdsData> OnAdCloseEvent;
        public event Action<GSMAdsData, Exception> OnAdOpenFailEvent;
        public event Action<Exception> OnAdLoadFailEvent;

        public void HandleConfigLoaded(GSM.Ads.GSMAds.AdsConfig config) { }
        public void Initialize() { }
        public bool IsBannerAdsReady() => false;
        public bool IsInterstitialAdsReady() => isInterstitialReady;
        public bool IsVideoRewardAdsReady() => isVideoReady;
        public void LoadAds(GSMAdsType type) { }
        public void LoadInterstitial() { }
        public void LoadRewardedVideo() { }
        public bool ShowIconAd(GSMAdsType type) => false;
        
        public bool ShowInterstitial(Action onAdClosed, Action onShowFail = null)
        {
            showInterstitialCalled = true;
            onAdClosed?.Invoke();
            return true;
        }

        public bool ShowInterstitial(GSMAdsType type, Action onAdClosed, Action onShowFail = null) => ShowInterstitial(onAdClosed, onShowFail);

        public bool ShowVideoAds(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null)
        {
            showVideoCalled = true;
            onUserEarnedReward?.Invoke();
            onAdClosed?.Invoke();
            return true;
        }

        public bool ShowVideoAds(GSMAdsType type, Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null) => ShowVideoAds(onUserEarnedReward, onAdClosed, onShowFail);

        public GSMAdsData GetAdsData(GSMAdsType type) => isVideoReady || isInterstitialReady ? new GSMAdsData("", type, "", "", "") : null;
        public void RaiseAdFailed(GSMAdsType type, Exception ex) { }
    }

    public class MockAdOuthousePresenter : IAdOuthousePresenter
    {
        public bool isVideoReady = true;
        public bool isInterstitialReady = true;
        public bool showVideoCalled = false;
        public bool showInterstitialCalled = false;

        public void AddAdOutHouseController(IAdsInterface adController) { }
        public void Initialize() { }
        public bool IsInterstitialAdsReady() => isInterstitialReady;
        public bool IsVideoRewardAdsReady() => isVideoReady;

        public bool ShowInterstitial(Action onShowCompleted, Action onAdClosed, Action onShowFail = null)
        {
            showInterstitialCalled = true;
            onShowCompleted?.Invoke();
            onAdClosed?.Invoke();
            return true;
        }

        public bool ShowVideoAds(Action onUserEarnedReward, Action onAdClosed, Action onShowFail = null)
        {
            showVideoCalled = true;
            onUserEarnedReward?.Invoke();
            onAdClosed?.Invoke();
            return true;
        }
    }

    [TestFixture]
    public class AdsCoordinatorTests
    {
        private AdsCoordinator _coordinator;

        [SetUp]
        public void SetUp()
        {
            var go = new GameObject("CoordinatorObject");
            _coordinator = go.AddComponent<AdsCoordinator>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_coordinator != null)
            {
                GameObject.DestroyImmediate(_coordinator.gameObject);
            }
        }

        [Test]
        public void Bind_SetsPresentersCorrectly()
        {
            var inhouse = new MockAdInhousePresenter();
            var outhouse = new MockAdOuthousePresenter();

            _coordinator.Bind(inhouse, outhouse);

            Assert.That(_coordinator.GetInhousePresenter(), Is.EqualTo(inhouse));
            Assert.That(_coordinator.GetOuthousePresenter(), Is.EqualTo(outhouse));
        }
    }
}
