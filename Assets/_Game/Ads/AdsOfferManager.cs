using UnityEngine;
using HeroTower.Core;
using HeroTower.Events;

public enum AdsOfferType
{
    RemoveAds,
    VideoMeter
}

public class AdsOfferManager : Singleton<AdsOfferManager>
{
    private const int RemoveAdsOfferThreshold = 2;
    private const int VideoMeterOfferThreshold = 3;
    private const int MinProgressLevelId = 5;

    private bool _hasPendingRemoveAdsOffer;
    private bool _hasPendingVideoMeterOffer;

    public bool HasPendingOffer => _hasPendingRemoveAdsOffer || _hasPendingVideoMeterOffer;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable() => EventBus<RemoveAdsPurchasedEvent>.Subscribe(HandleRemoveAdsPurchased);
    private void OnDisable() => EventBus<RemoveAdsPurchasedEvent>.Unsubscribe(HandleRemoveAdsPurchased);

    public void NotifyInterstitialShownCount(int newCount)
    {
        var dataManager = DataManager.Instance;
        if (dataManager == null || dataManager.PlayerData.HasRemoveAds) return;
        if (GameManager.Instance == null || GameManager.Instance.CurrentProgressLevelId < MinProgressLevelId) return;

        if (newCount == RemoveAdsOfferThreshold && !dataManager.PlayerData.HasShownRemoveAdsOfferToday)
        {
            dataManager.MarkRemoveAdsOfferShownToday();
            _hasPendingRemoveAdsOffer = true;
        }
        else if (newCount == VideoMeterOfferThreshold && !dataManager.PlayerData.HasShownVideoMeterOfferToday)
        {
            dataManager.MarkVideoMeterOfferShownToday();
            _hasPendingVideoMeterOffer = true;
        }
    }

    public bool TryConsumePendingOffer(out AdsOfferType offerType)
    {
        if (_hasPendingRemoveAdsOffer)
        {
            _hasPendingRemoveAdsOffer = false;
            offerType = AdsOfferType.RemoveAds;
            return true;
        }

        if (_hasPendingVideoMeterOffer)
        {
            _hasPendingVideoMeterOffer = false;
            offerType = AdsOfferType.VideoMeter;
            return true;
        }

        offerType = default;
        return false;
    }

    private void HandleRemoveAdsPurchased(RemoveAdsPurchasedEvent evt)
    {
        _hasPendingRemoveAdsOffer = false;
        _hasPendingVideoMeterOffer = false;
    }
}