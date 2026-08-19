using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using TMPro;
using UnityEngine;
using Cysharp.Text;

namespace HeroTower.UI
{
    public class CurrencyDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI currencyText;
        [SerializeField] private float punchDuration = 0.3f;
        [SerializeField] private RectTransform coinFlyTarget;
        
        private bool _isManualMode;

        public RectTransform CoinFlyTarget => coinFlyTarget != null ? coinFlyTarget : transform as RectTransform;
        
        private void OnEnable()
        {
            EventBus<CurrencyChangedEvent>.Subscribe(OnCurrencyChanged);
            
            Refresh();
        }

        private void OnDisable()
        {
            EventBus<CurrencyChangedEvent>.Unsubscribe(OnCurrencyChanged);
        }
        
        public void Refresh()
        {
            if (DataManager.Instance == null) return;
            UpdateText(DataManager.Instance.PlayerData.Currency, animate: false);
        }
        
        public void BeginManualUpdate() => _isManualMode = true;
        
        public void ApplyManualValue(int value, bool animate = false)
        {
            if (!_isManualMode) return;
            UpdateText(value, animate: animate);
        }
        
        public void EndManualUpdate()
        {
            _isManualMode = false;
            Refresh();
        }
        
        private void OnCurrencyChanged(CurrencyChangedEvent evt)
        {
            if (_isManualMode) return;
            UpdateText(evt.NewValue, animate: true);
        }

        private void UpdateText(int value, bool animate)
        {
            if (value >= 100000)
            {
                using (var sb = MoneyFormatter.Format(value))
                {
                    currencyText.SetText(sb);
                };
            }
            else currencyText.SetText(value);

            if (animate)
            {
                currencyText.transform.DOKill(true);
                currencyText.transform
                    .DOPunchScale(Vector3.one * 0.3f, punchDuration, vibrato: 5)
                    .SetUpdate(true);
            }
        }

        private void OnDestroy()
        {
            currencyText.transform.DOKill();
        }
    }
}