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

        private void OnCurrencyChanged(CurrencyChangedEvent evt)
        {
            UpdateText(evt.NewValue, animate: true);
        }

        private void UpdateText(int value, bool animate)
        {
            using (var sb = MoneyFormatter.Format(value, format: "0"))
            {
                currencyText.SetText(sb);
            };
            
            if (animate)
            {
                currencyText.transform.DOKill();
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