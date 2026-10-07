using Cysharp.Text;
using HeroTower.Core;
using HeroTower.Events;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    // Relic Book trong InGame — dừng game khi mở (timeScale 0, khoá input, dừng countdown).
    // Relic chưa gặp hiện "?", mở khoá khi xuất hiện lần đầu trong popup.
    public class RelicBookPanel : PopupUI
    {
        [SerializeField] private RelicBookSlot slotPrefab;
        [SerializeField] private Transform slotParent;
        [SerializeField] private TextMeshProUGUI progressText;

        private readonly List<RelicBookSlot> _slots = new();
        private bool _isPausing;
        private bool _pausedCountdown;
        private bool _disabledInput;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void OnEnable() => EventBus<RunResetEvent>.Subscribe(HandleRunReset);

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus<RunResetEvent>.Unsubscribe(HandleRunReset);
        }

        // Restart / level mới: đóng Book ngay, không tween; level mới tự lo countdown + input.
        private void HandleRunReset(RunResetEvent evt)
        {
            if (!IsOpen) return;

            StopAnimation();
            _canClick = false;
            panel.SetActive(false);

            _pausedCountdown = false;
            _disabledInput = false;
            ResumeGame();
        }

        public override void Show(Action callback = null)
        {
            Rebuild();
            PauseGame();
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            ResumeGame();
            base.Hide(callback);
        }

        // Chỉ khôi phục những gì Book đã tự dừng (countdown/input có thể đang bị hệ khác giữ).
        private void PauseGame()
        {
            if (_isPausing) return;
            _isPausing = true;

            var inGameUI = UIManager.Instance != null ? UIManager.Instance.InGameUI : null;
            _pausedCountdown = inGameUI != null && !inGameUI.IsCountdownPaused;
            if (_pausedCountdown) inGameUI.PauseCountdown();

            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            _disabledInput = player != null && player.IsInputEnabled;
            if (_disabledInput) player.SetInputEnabled(false);

            Time.timeScale = 0f;
        }

        private void ResumeGame()
        {
            if (!_isPausing) return;
            _isPausing = false;

            Time.timeScale = 1f;

            if (_pausedCountdown)
                UIManager.Instance?.InGameUI?.ResumeCountdown();

            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (_disabledInput && player != null)
                player.SetInputEnabled(true);

            _pausedCountdown = false;
            _disabledInput = false;
        }

        // Popup chọn relic / Last Resort bị hoãn trong lúc mở Book → chạy lại hàng đợi Idle khi đóng.
        protected override void OnHideComplete()
        {
            base.OnHideComplete();
            RelicManager.Instance?.RunIdleQueue();
        }

        private void Rebuild()
        {
            var database = RelicManager.Instance != null ? RelicManager.Instance.Database : null;
            var relics = database != null ? database.Relics : null;
            var dataManager = DataManager.Instance;

            int total = relics != null ? relics.Count : 0;
            int discovered = 0;

            while (_slots.Count < total && slotPrefab != null && slotParent != null)
                _slots.Add(Instantiate(slotPrefab, slotParent));

            for (int i = 0; i < _slots.Count; i++)
            {
                bool active = i < total;
                _slots[i].gameObject.SetActive(active);
                if (!active) continue;

                var relic = relics[i];
                bool isDiscovered = relic != null && dataManager != null && dataManager.IsRelicDiscovered(relic.relicId);
                if (isDiscovered) discovered++;

                _slots[i].Bind(relic, isDiscovered);
            }

            if (progressText != null)
                progressText.SetText(ZString.Concat(discovered, "/", total, " Collected"));
        }
    }
}
