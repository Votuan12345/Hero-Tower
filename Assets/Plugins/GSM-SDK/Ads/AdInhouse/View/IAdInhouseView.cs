using System;
using GSM.Models;

namespace GSM.Ads.AdInhouse
{
    public interface IAdInhouseView
    {
        void SaveGSMAdsData(string serializedData);
        string LoadGSMAdsData();
        void StartCoroutineDownload(AdsItem element, string folderPath, Action<AdsItem> onComplete);
        void RemoveOldFiles(string folderPath, int limit);
        bool IsNetworkEnabled();
        void SpawnVideoAds(GSMAdsData adsData, Action onUserEarnedReward, Action onAdClosed);
        void SpawnInterstitial(GSMAdsData adsData, Action onAdClosed);
    }
}
