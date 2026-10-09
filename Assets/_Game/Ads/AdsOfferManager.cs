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
    private bool _hasPendingRemoveAdsOffer;
    private bool _hasPendingVideoMeterOffer;

    // Video Meter kịch bản TapJoy tính theo session (mở lại game thì reset).
    private int _interShownThisSession;
    private bool _hasShownVideoMeterThisSession;

    public bool HasPendingOffer => _hasPendingRemoveAdsOffer || _hasPendingVideoMeterOffer;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable() => EventBus<RemoveAdsPurchasedEvent>.Subscribe(HandleRemoveAdsPurchased);
    private void OnDisable() => EventBus<RemoveAdsPurchasedEvent>.Unsubscribe(HandleRemoveAdsPurchased);

    // newCount = số inter đã show trong ngày (DataManager.RegisterInterstitialShownToday).
    public void NotifyInterstitialShownCount(int newCount)
    {
        _interShownThisSession++;

        var dataManager = DataManager.Instance;
        if (dataManager == null || GameManager.Instance == null) return;

        var playerData = dataManager.PlayerData;
        int level = GameManager.Instance.CurrentProgressLevelId + 1;

        if (AdsOfferRule.ShouldOfferRemoveAds(level, newCount, playerData.HasShownRemoveAdsOfferToday, playerData.HasRemoveAds))
        {
            dataManager.MarkRemoveAdsOfferShownToday();
            _hasPendingRemoveAdsOffer = true;
        }

        // Video Meter: Normal tính theo ngày, TapJoy tính theo session.
        var scenario = AdsScenario.Current;
        if (scenario == AdsScenarioType.Normal)
        {
            if (AdsOfferRule.ShouldOfferVideoMeter(scenario, level, newCount, playerData.HasShownVideoMeterOfferToday, playerData.HasRemoveAds))
            {
                dataManager.MarkVideoMeterOfferShownToday();
                _hasPendingVideoMeterOffer = true;
            }
        }
        else if (AdsOfferRule.ShouldOfferVideoMeter(scenario, level, _interShownThisSession, _hasShownVideoMeterThisSession, playerData.HasRemoveAds))
        {
            _hasShownVideoMeterThisSession = true;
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