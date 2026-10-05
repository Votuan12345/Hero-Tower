using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Relic;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class CurrentRelicsPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform root;
        [SerializeField] private Vector2 hiddenAnchoredPosition;
        [SerializeField] private Vector2 shownAnchoredPosition;
        [SerializeField, Min(0f)] private float slideDuration = 0.25f;
        [SerializeField] private Image slotPrefab;
        [SerializeField] private Transform slotParent;

        private readonly List<Image> _slots = new();
        private Tween _slideTween;
        private bool _isShown;

        private void OnEnable()
        {
            EventBus<RelicAcquiredEvent>.Subscribe(HandleRelicAcquired);
            EventBus<RunResetEvent>.Subscribe(HandleRunReset);

            SetShown(false, instant: true);
            RebuildFromManager();
        }

        private void OnDisable()
        {
            EventBus<RelicAcquiredEvent>.Unsubscribe(HandleRelicAcquired);
            EventBus<RunResetEvent>.Unsubscribe(HandleRunReset);

            _slideTween?.Kill();
            _slideTween = null;
        }

        public void Toggle() => SetShown(!_isShown, instant: false);

        public void Rebuild(IReadOnlyList<RelicRuntime> owned)
        {
            int count = owned != null ? owned.Count : 0;

            while (_slots.Count < count && slotPrefab != null && slotParent != null)
                _slots.Add(Instantiate(slotPrefab, slotParent));

            for (int i = 0; i < _slots.Count; i++)
            {
                bool active = i < count;
                _slots[i].gameObject.SetActive(active);
                if (!active) continue;

                var data = owned[i].Data;
                _slots[i].sprite = data != null ? data.icon : null;
            }
        }

        private void HandleRelicAcquired(RelicAcquiredEvent evt) => RebuildFromManager();

        private void HandleRunReset(RunResetEvent evt)
        {
            SetShown(false, instant: true);
            RebuildFromManager();
        }

        private void RebuildFromManager() =>
            Rebuild(RelicManager.Instance != null ? RelicManager.Instance.OwnedRelics : null);

        private void SetShown(bool shown, bool instant)
        {
            _isShown = shown;
            if (root == null) return;

            _slideTween?.Kill();
            var target = shown ? shownAnchoredPosition : hiddenAnchoredPosition;

            if (instant)
            {
                root.anchoredPosition = target;
                _slideTween = null;
                return;
            }

            _slideTween = root.DOAnchorPos(target, slideDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnComplete(() => _slideTween = null);
        }
    }
}
