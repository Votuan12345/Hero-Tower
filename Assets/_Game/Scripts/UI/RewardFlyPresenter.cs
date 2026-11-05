using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Level;
using UnityEngine;

namespace HeroTower.UI
{
    public class RewardFlyPresenter : MonoBehaviour, IRewardFlyPresenter
    {
        [SerializeField] private RewardCollector rewardCollector;
        [SerializeField] private RewardValue coinRewardPrefab;
        [SerializeField] private RewardValue keyRewardPrefab;
        [SerializeField] private CurrencyDisplay currencyDisplay;
        [SerializeField] private KeyDisplay keyDisplay;

        private UnityEngine.Camera _mainCamera;

        private void OnEnable() => GameManager.Instance?.SetRewardFlyPresenter(this);

        private void OnDisable() => GameManager.Instance?.ClearRewardFlyPresenter(this);

        public async UniTask PlayCoinFlyAsync(int startValue, int amount, Vector3 worldPosition, CancellationToken ct)
        {
            if (amount <= 0 || rewardCollector == null || coinRewardPrefab == null || currencyDisplay == null)
                return;

            currencyDisplay.BeginManualUpdate();
            var runningTotal = startValue;

            void OnCoinLanded(int value)
            {
                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinFly);
                runningTotal += value;
                currencyDisplay.ApplyManualValue(runningTotal);
            }

            rewardCollector.OnRewardCollected += OnCoinLanded;

            try
            {
                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinAppear);
                await rewardCollector.CollectRewards(currencyDisplay.CoinFlyTarget, amount, coinRewardPrefab,
                    WorldToScreen(worldPosition), ct);
            }
            finally
            {
                rewardCollector.OnRewardCollected -= OnCoinLanded;
                currencyDisplay.EndManualUpdate();
            }
        }

        public async UniTask PlayKeyFlyAsync(int startValue, int amount, Vector3 worldPosition, CancellationToken ct)
        {
            if (amount <= 0 || rewardCollector == null || keyRewardPrefab == null || keyDisplay == null)
                return;

            keyDisplay.BeginManualUpdate();
            keyDisplay.ApplyManualValue(startValue);
            var runningTotal = startValue;

            void OnKeyLanded(int value)
            {
                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinFly);
                runningTotal += value;
                keyDisplay.ApplyManualValue(runningTotal);
            }

            rewardCollector.OnRewardCollected += OnKeyLanded;

            try
            {
                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCoinAppear);
                var showTask = keyDisplay.ShowAsync(ct);
                var flyTask = rewardCollector.CollectRewards(keyDisplay.KeyFlyTarget, amount, keyRewardPrefab,
                    WorldToScreen(worldPosition), ct);

                await UniTask.WhenAll(showTask, flyTask);
            }
            finally
            {
                rewardCollector.OnRewardCollected -= OnKeyLanded;
                keyDisplay.EndManualUpdate();
            }

            keyDisplay.HideAfterDelayAsync(ct).Forget();
        }

        private Vector3 WorldToScreen(Vector3 worldPosition)
        {
            if (_mainCamera == null)
                _mainCamera = UnityEngine.Camera.main;

            return _mainCamera != null ? _mainCamera.WorldToScreenPoint(worldPosition) : worldPosition;
        }
    }
}
