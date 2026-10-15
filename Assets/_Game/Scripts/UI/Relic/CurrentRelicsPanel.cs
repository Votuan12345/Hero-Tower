using System;
using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Relic;
using UnityEngine;

namespace HeroTower.UI
{
    // Panel relic đang sở hữu trong gameplay (không dừng game).
    // Mở: hiện panel rồi trượt vào màn hình. Đóng: trượt ra ngoài rồi ẩn.
    // Component đặt trên object luôn active (cha của `panel`) để vẫn nhận event khi panel ẩn.
    // Đặt dưới InGameUI để bị khoá chung với Home/Replay khi Win/Lose.
    public class CurrentRelicsPanel : PopupUI
    {
        [Header("Relic")]
        [SerializeField] private RelicTabButton tabButton;
        [SerializeField] private Vector2 hiddenAnchoredPosition;
        [SerializeField] private Vector2 shownAnchoredPosition;
        [Tooltip("Prefab slot: icon + tên + mô tả (button / newBadge để trống được).")]
        [SerializeField] private RelicCard slotPrefab;
        [SerializeField] private Transform slotParent;

        private readonly List<RelicCard> _slots = new();
        private bool _isOpen;

        private void OnEnable()
        {
            EventBus<RelicAcquiredEvent>.Subscribe(HandleRelicAcquired);
            EventBus<RunResetEvent>.Subscribe(HandleRunReset);
            EventBus<EnemyKilledEvent>.Subscribe(HandleEnemyKilled);
            EventBus<RelicDebtChangedEvent>.Subscribe(HandleDebtChanged);
            EventBus<PhaseEnteredEvent>.Subscribe(HandlePhaseEntered);
            EventBus<RelicSystemStateChangedEvent>.Subscribe(HandleSystemStateChanged);

            CloseImmediate();
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            EventBus<RelicAcquiredEvent>.Unsubscribe(HandleRelicAcquired);
            EventBus<RunResetEvent>.Unsubscribe(HandleRunReset);
            EventBus<EnemyKilledEvent>.Unsubscribe(HandleEnemyKilled);
            EventBus<RelicDebtChangedEvent>.Unsubscribe(HandleDebtChanged);
            EventBus<PhaseEnteredEvent>.Unsubscribe(HandlePhaseEntered);
            EventBus<RelicSystemStateChangedEvent>.Unsubscribe(HandleSystemStateChanged);
        }

        public void Open()
        {
            if (_isOpen || !IsSystemEnabled) return;

            _isOpen = true;
            tabButton?.SetVisible(false);
            Rebuild();
            Show();
        }

        // Intro / chuyển level: khoá nút tab (bấm nhầm lúc intro mở panel che màn hình); đang mở thì đóng.
        public void SetTabInteractable(bool interactable)
        {
            tabButton?.SetInteractable(interactable);
            if (!interactable && _isOpen) Hide();
        }

        public override void Hide(Action callback = null)
        {
            if (!_isOpen) return;

            _isOpen = false;
            AnimateHide(callback);
        }

        // ─── Tween: trượt vào / ra màn hình ────────────────────────────────

        protected override void AnimateShow(Action callback = null)
        {
            StopAnimation();
            main.anchoredPosition = hiddenAnchoredPosition;

            _mainTween = main.DOAnchorPos(shownAnchoredPosition, showDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    _mainTween = null;
                    OnShowComplete();
                    callback?.Invoke();
                });
        }

        protected override void AnimateHide(Action callback = null)
        {
            StopAnimation();
            _canClick = false;

            _mainTween = main.DOAnchorPos(hiddenAnchoredPosition, hideDuration)
                .SetEase(Ease.InCubic)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    _mainTween = null;
                    OnHideComplete();
                    callback?.Invoke();
                });
        }

        // Nút mở chỉ hiện lại khi panel đã đóng hoàn tất (2 nút cùng vị trí).
        protected override void OnHideComplete()
        {
            base.OnHideComplete();
            RefreshTabVisibility();
        }

        // ─── Data ──────────────────────────────────────────────────────────

        // Level dưới 2 phase (relic tắt) → tab ẩn. Relic bật → tab luôn hiện (kể cả chưa có relic → panel trống).
        private static bool IsSystemEnabled => RelicManager.Instance != null && RelicManager.Instance.IsSystemEnabled;

        private void Rebuild()
        {
            var manager = RelicManager.Instance;
            var owned = manager != null ? manager.OwnedRelics : null;
            int count = owned != null ? owned.Count : 0;

            while (_slots.Count < count && slotPrefab != null && slotParent != null)
                _slots.Add(Instantiate(slotPrefab, slotParent));

            for (int i = 0; i < _slots.Count; i++)
            {
                bool active = i < count;
                _slots[i].gameObject.SetActive(active);
                if (!active) continue;

                var relic = owned[i];
                _slots[i].Bind(new RelicCardData(relic.Data, false, manager.GetOwnedDescription(relic)), null);
            }
        }

        private void HandleRelicAcquired(RelicAcquiredEvent evt)
        {
            if (_isOpen)
                Rebuild();
            else
                RefreshTabVisibility();
        }

        private void HandleRunReset(RunResetEvent evt) => CloseImmediate();
        private void HandleSystemStateChanged(RelicSystemStateChangedEvent evt) => RefreshTabVisibility();

        // Số đếm {N} (Power Growth / Power Master / Forbidden Power) đổi theo kill, node, phase.
        private void HandleEnemyKilled(EnemyKilledEvent evt) => RefreshIfOpen();
        private void HandleDebtChanged(RelicDebtChangedEvent evt) => RefreshIfOpen();
        private void HandlePhaseEntered(PhaseEnteredEvent evt) => RefreshIfOpen();

        private void RefreshIfOpen()
        {
            if (_isOpen) Rebuild();
        }

        private void CloseImmediate()
        {
            StopAnimation();
            _isOpen = false;
            _canClick = false;

            if (main != null) main.anchoredPosition = hiddenAnchoredPosition;
            if (panel != null) panel.SetActive(false);

            RefreshTabVisibility();
        }

        private void RefreshTabVisibility() => tabButton?.SetVisible(!_isOpen && IsSystemEnabled);
    }
}
