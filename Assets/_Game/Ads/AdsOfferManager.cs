using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    private int _interFinishedThisSession;

    public bool HasPendingOffer => _hasPendingRemoveAdsOffer || _hasPendingVideoMeterOffer;

    private static bool IsRemoveAdsOfferV2 => AdsSegmentService.Current.RemoveAdsOfferV2Enabled;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        EventBus<RemoveAdsPurchasedEvent>.Subscribe(HandleRemoveAdsPurchased);
        EventBus<HomeEnteredEvent>.Subscribe(HandleHomeEntered);
    }

    private void OnDisable()
    {
        EventBus<RemoveAdsPurchasedEvent>.Unsubscribe(HandleRemoveAdsPurchased);
        EventBus<HomeEnteredEvent>.Unsubscribe(HandleHomeEntered);
    }

    private void Start()
    {
#if UNITY_EDITOR
        if (HeroTower.Level.EditorLevelTestSession.IsActive) return;
#endif
        DataManager.Instance?.RegisterSession();

        // Manager nằm ở scene Loading; UIManager (Main) chưa có → chờ Main load rồi mới xét popup.
        if (SceneManager.GetActiveScene().name == nameof(SceneId.Main))
            RequestRemoveAdsOfferNextFrameAsync(RemoveAdsOfferTrigger.SessionStartHome).Forget();
        else
            SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDestroy() => SceneManager.sceneLoaded -= HandleSceneLoaded;

    // sceneLoaded chạy trước Start của scene; đợi 1 frame để UIManager.Start bật popup root + hiện Home.
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != nameof(SceneId.Main)) return;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        RequestRemoveAdsOfferNextFrameAsync(RemoveAdsOfferTrigger.SessionStartHome).Forget();
    }

    public void NotifyInterstitialShownCount(int newCount)
    {
        var dataManager = DataManager.Instance;
        if (dataManager == null || GameManager.Instance == null) return;

        var playerData = dataManager.PlayerData;
        int level = GameManager.Instance.CurrentProgressLevelId + 1;

        if (!IsRemoveAdsOfferV2 &&
            AdsOfferRule.ShouldOfferRemoveAds(level, newCount, playerData.HasShownRemoveAdsOfferToday, playerData.HasRemoveAds))
        {
            dataManager.MarkRemoveAdsOfferShownToday();
            _hasPendingRemoveAdsOffer = true;
        }

        if (AdsOfferRule.ShouldOfferVideoMeter(level, newCount, playerData.HasShownVideoMeterOfferToday, playerData.HasRemoveAds))
        {
            dataManager.MarkVideoMeterOfferShownToday();
            _hasPendingVideoMeterOffer = true;
        }
    }

    // Inter đã đóng hẳn (kể cả EndCard).
    public void NotifyInterstitialFinished()
    {
        _interFinishedThisSession++;
        TryRequestRemoveAdsOffer(RemoveAdsOfferTrigger.InterstitialFinished);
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

    private void HandleHomeEntered(HomeEnteredEvent evt)
        => RequestRemoveAdsOfferNextFrameAsync(RemoveAdsOfferTrigger.ReturnHome).Forget();

    private async UniTaskVoid RequestRemoveAdsOfferNextFrameAsync(RemoveAdsOfferTrigger trigger)
    {
        if (await UniTask.NextFrame(this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow()) return;
        TryRequestRemoveAdsOffer(trigger);
    }

    private void TryRequestRemoveAdsOffer(RemoveAdsOfferTrigger trigger)
    {
        if (!IsRemoveAdsOfferV2) return;
        if (ManagerAds.ins != null && ManagerAds.ins.isMarketing) return;

        var dataManager = DataManager.Instance;
        if (dataManager == null) return;

        var data = dataManager.PlayerData;
        long now = System.DateTime.UtcNow.Ticks;
        bool inCooldown = RemoveAdsOfferV2Rule.IsInCooldown(data.RemoveAdsOfferLastShownUtcTicks, now,
            AdsSegmentService.Current.RemoveAdsOfferCooldownSec);
        if (!RemoveAdsOfferV2Rule.ShouldShow(trigger, data.IsRemoveAdsOfferUnlocked, data.HasRemoveAds,
                data.CurrentLevelId, data.SessionCount, _interFinishedThisSession, inCooldown))
            return;

        dataManager.UnlockRemoveAdsOffer();
        dataManager.MarkRemoveAdsOfferShown(now);
        EventBus<RemoveAdsOfferRequestedEvent>.Raise(new RemoveAdsOfferRequestedEvent());
    }

    private void HandleRemoveAdsPurchased(RemoveAdsPurchasedEvent evt)
    {
        _hasPendingRemoveAdsOffer = false;
        _hasPendingVideoMeterOffer = false;
    }
}
