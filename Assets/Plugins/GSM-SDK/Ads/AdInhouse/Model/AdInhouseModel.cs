using System;
using GSM.Models;

namespace GSM.Ads.AdInhouse
{
    /// <summary>
    /// Pure C# Model for managing InHouse Ads data and state.
    /// Handles ads store, config state, and file limits without Unity MonoBehaviour dependencies.
    /// </summary>
    public class AdInhouseModel
    {
        private GSMAdsStore _adsStore;
        private Action _saveDataCallback;
        
        public string AdsFolderPath { get; private set; }
        public int FileLimitCount { get; private set; } = 30; // Default limit
        public bool EnableFirstRequestAds { get; private set; }

        public AdInhouseModel(string persistentDataPath, Action saveDataCallback)
        {
            _adsStore = new GSMAdsStore();
            AdsFolderPath = persistentDataPath + "/adinhouse";
            _saveDataCallback = saveDataCallback;
        }

        public void LoadData(string json)
        {
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _adsStore = UnityEngine.JsonUtility.FromJson<GSMAdsStore>(json);
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError("Error loading InHouse Ad data: " + ex.Message);
                }
            }
        }

        public string SerializeData()
        {
            return Newtonsoft.Json.JsonConvert.SerializeObject(_adsStore);
        }

        public void UpdateConfig(GSM.Ads.GSMAds.AdsConfig config)
        {
            FileLimitCount = config.fileLimitCount;
            EnableFirstRequestAds = config.enableFirstRequestAds;
        }

        public GSMAdsData GetAdsData(GSMAdsType type)
        {
            return _adsStore.GetAdsData(type);
        }

        public void ResetAds(GSMAdsType type)
        {
            _adsStore.ResetAds(type);
        }

        public void UpdateAdsData(Campaign campaign, AdsItem element)
        {
            _adsStore.UpdateAdsData(campaign, element, AdsFolderPath);
            // Notify presenter to save data
            _saveDataCallback?.Invoke();
        }

        public GSMAdsData GetIconAd() => _adsStore.GetIconAd();
        public GSMAdsData GetInterstitialAd() => _adsStore.GetInterstitialAd();
        public GSMAdsData GetVideoAd() => _adsStore.GetVideoAd();
    }
}
