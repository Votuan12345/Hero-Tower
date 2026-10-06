using HeroTower.Core;
using HeroTower.Events;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    // Con của Player (cạnh EnergyRingView): số node còn lại trước khi Forbidden Power trả Debt.
    // Component đặt trên object luôn active; chỉ bật/tắt root.
    public class RelicDebtCountdownView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text countText;

        private void OnEnable()
        {
            EventBus<RelicDebtChangedEvent>.Subscribe(HandleDebtChanged);
            EventBus<RunResetEvent>.Subscribe(HandleRunReset);

            var countdown = RelicManager.Instance != null ? RelicManager.Instance.Run.FindActiveCountdown() : null;
            SetState(countdown != null, countdown?.CountdownRemaining ?? 0);
        }

        private void OnDisable()
        {
            EventBus<RelicDebtChangedEvent>.Unsubscribe(HandleDebtChanged);
            EventBus<RunResetEvent>.Unsubscribe(HandleRunReset);
        }

        private void HandleDebtChanged(RelicDebtChangedEvent evt) => SetState(evt.Active, evt.RemainingNodes);

        private void HandleRunReset(RunResetEvent evt) => SetState(false, 0);

        private void SetState(bool active, int remaining)
        {
            if (root != null) root.SetActive(active);
            if (active && countText != null) countText.SetText(remaining.ToString());
        }
    }
}
