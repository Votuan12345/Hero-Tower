using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;

namespace HeroTower.UI
{
    [RequireComponent(typeof(UIManager))]
    public class LevelResultPresenter : MonoBehaviour
    {
        [SerializeField] private float offerPopupDelayAfterWinShown = 1.5f;

        private UIManager _ui;
        private CancellationTokenSource _pendingPopupsCts;
        private LevelWonEvent _lastWin;

        private void Awake() => _ui = GetComponent<UIManager>();

        private void OnEnable()
        {
            EventBus<LevelWonEvent>.Subscribe(HandleLevelWon);
            EventBus<LevelLostEvent>.Subscribe(HandleLevelLost);
            EventBus<LevelStartedEvent>.Subscribe(HandleLevelStarted);
            EventBus<HomeEnteredEvent>.Subscribe(HandleHomeEntered);
        }

        private void OnDisable()
        {
            EventBus<LevelWonEvent>.Unsubscribe(HandleLevelWon);
            EventBus<LevelLostEvent>.Unsubscribe(HandleLevelLost);
            EventBus<LevelStartedEvent>.Unsubscribe(HandleLevelStarted);
            EventBus<HomeEnteredEvent>.Unsubscribe(HandleHomeEntered);
            CancelPendingPopups();
        }

        private void HandleLevelStarted(LevelStartedEvent evt) => CancelPendingPopups();

        private void HandleHomeEntered(HomeEnteredEvent evt) => CancelPendingPopups();

        private void HandleLevelWon(LevelWonEvent evt)
        {
            _lastWin = evt;
            _ui.ShowWinPopup(
                new WinData
                {
                    LevelId = evt.NextLevelId,
                    CoinEarned = evt.CoinEarned,
                    ShowPrincess = evt.IsRescueLevel
                },
                onClosed: HandleWinPopupClosed,
                onShown: HandleWinPopupShown,
                onMultiplyClicked: CancelPendingPopups);
        }

        private void HandleLevelLost(LevelLostEvent evt)
        {
            _ui.ShowLosePopup(
                onRestart: () => GameManager.Instance?.RestartLevel(),
                onRevive: () => GameManager.Instance?.Revive(),
                canRevive: evt.CanRevive,
                showPrincess: evt.IsRescueLevel);
        }

        private void HandleWinPopupClosed()
        {
            CancelPendingPopups();

            if (_lastWin.HasTreasure)
            {
                _ui.ShowTreasurePopup(onClosed: () => GameManager.Instance?.NextLevel());
                return;
            }

            GameManager.Instance?.NextLevel();
        }

        private void HandleWinPopupShown()
        {
            CancelPendingPopups();
            _pendingPopupsCts = new CancellationTokenSource();
            ShowPendingOfferAfterWinAsync(_lastWin.NextLevelId, _pendingPopupsCts.Token).Forget();
        }

        private void CancelPendingPopups()
        {
            if (_pendingPopupsCts == null) return;

            _pendingPopupsCts.Cancel();
            _pendingPopupsCts.Dispose();
            _pendingPopupsCts = null;
        }

        // Offer và Rate cùng đè lên Win popup nên chỉ hiện 1 cái: Offer ưu tiên.
        // Popup bị huỷ (Win đóng / x2 Ads) chưa tính là đã hiện → tự dời sang end level kế tiếp.
        private async UniTaskVoid ShowPendingOfferAfterWinAsync(int completedLevel, CancellationToken token)
        {
            bool hasPendingOffer = AdsOfferManager.Instance != null && AdsOfferManager.Instance.HasPendingOffer;
            if (!hasPendingOffer && !IsRatePopupDue(completedLevel))
                return;

            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(offerPopupDelayAfterWinShown), ignoreTimeScale: true,
                    cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (AdsOfferManager.Instance != null && AdsOfferManager.Instance.TryConsumePendingOffer(out var offerType))
            {
                _ui.ShowAdsOfferPopup(offerType);
                return;
            }

            if (IsRatePopupDue(completedLevel) && _ui.ShowRatePopup(completedLevel))
                DataManager.Instance?.MarkRatePopupShown(completedLevel);
        }

        private static bool IsRatePopupDue(int completedLevel)
        {
            var playerData = DataManager.Instance?.PlayerData;
            if (playerData == null) return false;

            return RatePopupRule.IsDue(completedLevel, playerData.LastRatePopupShownLevel, playerData.HasRatedApp);
        }
    }
}
