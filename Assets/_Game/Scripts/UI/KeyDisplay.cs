using Cysharp.Text;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    public class KeyDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI keyText;
        [SerializeField] private float punchDuration = 0.3f;

        private void OnEnable()
        {
            EventBus<KeyCountChangedEvent>.Subscribe(OnKeyCountChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus<KeyCountChangedEvent>.Unsubscribe(OnKeyCountChanged);
        }

        private void OnKeyCountChanged(KeyCountChangedEvent evt)
        {
            UpdateText(evt.NewValue, animate: true);
        }

        private void Refresh()
        {
            if (DataManager.Instance == null) return;
            UpdateText(DataManager.Instance.GetKeyCollected(), animate: false);
        }

        private void UpdateText(int value, bool animate)
        {
            keyText.SetText(ZString.Concat(value, "/3"));

            if (animate)
            {
                keyText.transform.DOKill();
                keyText.transform
                    .DOPunchScale(Vector3.one * 0.3f, punchDuration, vibrato: 5)
                    .SetUpdate(true)
                    .SetLink(keyText.gameObject);
            }
        }

        private void OnDestroy() => keyText.transform.DOKill();
    }
}