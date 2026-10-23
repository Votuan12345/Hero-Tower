using NUnit.Framework;
using GSM.Ads.AdInhouse;
using GSM.Models;
using System;
using System.Collections.Generic;

namespace GSM.Ads.Tests
{
    public class MockAdInhouseView : IAdInhouseView
    {
        public bool isNetworkEnabled = true;
        public string loadedData = "";
        public bool removeOldFilesCalled;
        public bool spawnVideoCalled;
        public bool spawnInterstitialCalled;

        public bool IsNetworkEnabled() => isNetworkEnabled;
        
        public string LoadGSMAdsData() => loadedData;
        public void SaveGSMAdsData(string data) 
        {
            loadedData = data;
        }

        public void RemoveOldFiles(string rootDirectData, int fileCountLimit)
        {
            removeOldFilesCalled = true;
        }

        public void SpawnInterstitial(GSMAdsData inhouseAds, Action onAdClosed)
        {
            spawnInterstitialCalled = true;
            onAdClosed?.Invoke();
        }

        public void SpawnVideoAds(GSMAdsData inhouseAds, Action onUserEarnedReward, Action onAdClosed)
        {
            spawnVideoCalled = true;
            onUserEarnedReward?.Invoke();
            onAdClosed?.Invoke();
        }

        public void StartCoroutineDownload(AdsItem element, string adsFolderPath, Action<AdsItem> onCompleted)
        {
            // Simulate instant download
            onCompleted?.Invoke(element);
        }
    }

    [TestFixture]
    public class AdInhousePresenterTests
    {
        private MockAdInhouseView _mockView;
        private AdInhouseModel _model;
        private AdInhousePresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            _mockView = new MockAdInhouseView();
            _model = new AdInhouseModel("testpath", () => { });
            _presenter = new AdInhousePresenter(_mockView, _model);
        }

        [Test]
        public void Initialize_LoadsDataFromView()
        {
            // Note: Since _model deserializes, "loadedData" needs to be a valid JSON or empty
            _mockView.loadedData = "";
            Assert.DoesNotThrow(() => _presenter.Initialize());
        }

        [Test]
        public void HandleConfigLoaded_UpdatesModelAndRemovesOldFiles()
        {
            var config = new GSM.Ads.GSMAds.AdsConfig 
            { 
                 fileLimitCount = 5,
                 enableFirstRequestAds = false
            };
            
            _presenter.HandleConfigLoaded(config);

            Assert.That(_model.FileLimitCount, Is.EqualTo(5));
            Assert.That(_mockView.removeOldFilesCalled, Is.True);
        }

        [Test]
        public void IsVideoRewardAdsReady_WhenNoNetwork_ReturnsFalse()
        {
            _mockView.isNetworkEnabled = false;
            Assert.That(_presenter.IsVideoRewardAdsReady(), Is.False);
        }

        [Test]
        public void ShowVideoAds_WhenNotReady_ReturnsFalse()
        {
            _mockView.isNetworkEnabled = true;
            
            bool result = _presenter.ShowVideoAds(GSMAdsType.VideoAdPortrait, null, null);
            
            Assert.That(result, Is.False);
            Assert.That(_mockView.spawnVideoCalled, Is.False);
        }

        [Test]
        public void ShowInterstitial_WhenNotReady_ReturnsFalse()
        {
            _mockView.isNetworkEnabled = true;
            
            bool result = _presenter.ShowInterstitial(GSMAdsType.AdFullPortrait, null);
            
            Assert.That(result, Is.False);
            Assert.That(_mockView.spawnInterstitialCalled, Is.False);
        }
    }
}
