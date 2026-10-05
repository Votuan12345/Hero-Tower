using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    // Con của Player (world-space canvas): vòng Energy + tooltip "MAX RELIC".
    public class EnergyRingView : MonoBehaviour
    {
        [SerializeField] private Image fill;
        [SerializeField] private GameObject maxTooltip;
        [SerializeField, Min(0f)] private float tooltipDuration = 1.5f;

        private CancellationTokenSource _tooltipCts;

        private void OnEnable()
        {
            EventBus<RelicEnergyChangedEvent>.Subscribe(HandleEnergyChanged);
            EventBus<RelicMaxTooltipEvent>.Subscribe(HandleMaxTooltip);

            if (maxTooltip != null) maxTooltip.SetActive(false);

            var run = RelicManager.Instance != null ? RelicManager.Instance.Run : null;
            SetFill(run != null ? run.Energy : 0, run != null ? run.MaxEnergy : 1);
        }

        private void OnDisable()
        {
            EventBus<RelicEnergyChangedEvent>.Unsubscribe(HandleEnergyChanged);
            EventBus<RelicMaxTooltipEvent>.Unsubscribe(HandleMaxTooltip);

            CancelTooltip();
            if (maxTooltip != null) maxTooltip.SetActive(false);
        }

        private void HandleEnergyChanged(RelicEnergyChangedEvent evt) => SetFill(evt.Energy, evt.Max);

        private void SetFill(int energy, int max)
        {
            if (fill == null) return;
            fill.fillAmount = max > 0 ? Mathf.Clamp01((float)energy / max) : 0f;
        }

        private void HandleMaxTooltip(RelicMaxTooltipEvent evt)
        {
            if (maxTooltip == null) return;

            CancelTooltip();
            _tooltipCts = new CancellationTokenSource();
            ShowTooltipAsync(_tooltipCts.Token).Forget();
        }

        private async UniTaskVoid ShowTooltipAsync(CancellationToken ct)
        {
            maxTooltip.SetActive(true);
            try
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(tooltipDuration), ignoreTimeScale: true, cancellationToken: ct);
            }
            catch (System.OperationCanceledException)
            {
                return;
            }

            maxTooltip.SetActive(false);
        }

        private void CancelTooltip()
        {
            _tooltipCts?.Cancel();
            _tooltipCts?.Dispose();
            _tooltipCts = null;
        }
    }
}
