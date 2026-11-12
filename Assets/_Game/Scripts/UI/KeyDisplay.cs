using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;

namespace HeroTower.UI
{
    [System.Serializable]
    public struct KeyItem
    {
        public GameObject keyOn;
        public GameObject keyOff;
    }

    public class KeyDisplay : MonoBehaviour
    {
        [SerializeField] private List<KeyItem> keyItems;

        [Header("Reward Popup Mode (instance riêng InGameUI — bản Home để mặc định, không đụng)")]
        [SerializeField] private RectTransform root;
        [SerializeField] private RectTransform keyFlyTarget;
        [SerializeField] private bool startHiddenOffscreen = false; // chỉ bật true cho instance InGameUI
        [SerializeField] private Vector2 hiddenAnchoredPosition;
        [SerializeField] private Vector2 shownAnchoredPosition;
        [SerializeField] private float enterDuration = 0.3f;
        [SerializeField] private float exitDuration = 0.25f;
        [SerializeField] private Ease enterEase = Ease.OutBack;
        [SerializeField] private Ease exitEase = Ease.InBack;
        [SerializeField, Min(0f)] private float hideDelayAfterLand = 1.5f;

        public RectTransform KeyFlyTarget => keyFlyTarget != null ? keyFlyTarget : transform as RectTransform;

        private bool _isManualMode;
        private Tween _moveTween;
        private CancellationTokenSource _autoHideCts;

        private RectTransform Rect => root != null ? root : transform as RectTransform;

        private void Awake()
        {
            if (!startHiddenOffscreen) return;

            SnapTo(hiddenAnchoredPosition);
        }

        private void OnEnable()
        {
            EventBus<KeyCountChangedEvent>.Subscribe(OnKeyCountChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus<KeyCountChangedEvent>.Unsubscribe(OnKeyCountChanged);
        }

        private void OnDestroy()
        {
            _moveTween?.Kill();
            CancelAutoHide();
        }

        private void OnKeyCountChanged(KeyCountChangedEvent evt)
        {
            if (_isManualMode) return;
            UpdateUI(evt.NewValue);
        }

        private void Refresh()
        {
            if (_isManualMode) return;
            if (DataManager.Instance == null) return;
            UpdateUI(DataManager.Instance.GetKeyCollected());
        }

        private void UpdateUI(int value)
        {
            for (int i = 0; i < keyItems.Count; i++)
            {
                bool isOn = i < value;
                keyItems[i].keyOn.SetActive(isOn);
                keyItems[i].keyOff.SetActive(!isOn);
            }
        }

        public void BeginManualUpdate() => _isManualMode = true;

        public void ApplyManualValue(int value)
        {
            if (!_isManualMode) return;
            UpdateUI(value);
        }

        public void EndManualUpdate()
        {
            _isManualMode = false;
            Refresh();
        }

        public int SlotCount => keyItems.Count;

        public RectTransform GetKeyIcon(int index) => keyItems[index].keyOn.transform as RectTransform;

        public void PunchKey(int index)
        {
            if (index < 0 || index >= keyItems.Count) return;

            var icon = keyItems[index].keyOn.transform;
            icon.DOKill(true);
            icon.DOPunchScale(Vector3.one * 0.45f, 0.35f, 6, 0.6f)
                .SetUpdate(true)
                .SetTarget(icon);
        }

        public async UniTask ShowAsync(CancellationToken ct)
        {
            CancelAutoHide();

            var rect = Rect;
            if (rect == null) return;

            gameObject.SetActive(true);
            await MoveToAsync(rect, shownAnchoredPosition, enterDuration, enterEase, ct);
        }

        public async UniTaskVoid HideAfterDelayAsync(CancellationToken ct)
        {
            CancelAutoHide();
            _autoHideCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var token = _autoHideCts.Token;

            try
            {
                if (hideDelayAfterLand > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(hideDelayAfterLand), ignoreTimeScale: true, cancellationToken: token);

                var rect = Rect;
                if (rect != null)
                    await MoveToAsync(rect, hiddenAnchoredPosition, exitDuration, exitEase, token);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                gameObject.SetActive(false); // luôn tắt khi xong, kể cả bị cancel giữa chừng
            }
        }

        public void ResetForReuse()
        {
            _isManualMode = false;
            CancelAutoHide();
            _moveTween?.Kill();
            _moveTween = null;

            if (!startHiddenOffscreen) return; // no-op an toàn cho instance Home nếu lỡ gọi nhầm

            SnapTo(hiddenAnchoredPosition);
            gameObject.SetActive(false);
        }

        private async UniTask MoveToAsync(RectTransform rect, Vector2 target, float duration, Ease ease, CancellationToken ct)
        {
            _moveTween?.Kill();
            _moveTween = rect
                .DOAnchorPos(target, duration)
                .SetEase(ease)
                .SetUpdate(true); // chạy được ở timeScale = 0

            try
            {
                await _moveTween.ToUniTask(TweenCancelBehaviour.CancelAwait, cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void SnapTo(Vector2 position)
        {
            var rect = Rect;
            if (rect != null)
                rect.anchoredPosition = position;
        }

        private void CancelAutoHide()
        {
            _autoHideCts?.Cancel();
            _autoHideCts?.Dispose();
            _autoHideCts = null;
        }
    }
}