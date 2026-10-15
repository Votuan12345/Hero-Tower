using Cysharp.Text;
using HeroTower.Core;
using HeroTower.Relic;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    // Relic Book ở Home — chỉ hiển thị, không dính gameplay nên không cần dừng game.
    // Relic chưa chọn lần nào bị khoá ("?"), mở khoá khi được chọn lần đầu trong popup.
    public class RelicBookPanel : PopupUI
    {
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RelicBookSlot slotPrefab;
        [SerializeField] private Transform slotParent;
        [SerializeField] private TextMeshProUGUI progressText;

        [Header("Detail")]
        [SerializeField] private Image detailIcon;
        [SerializeField] private TextMeshProUGUI detailName;
        [SerializeField] private TextMeshProUGUI detailDescription;
        [SerializeField] private TextMeshProUGUI detailLevel;
        [SerializeField] private TextMeshProUGUI detailPhase;
        [Tooltip("Icon (?) cho panel khi chưa chọn relic và cho item bị khoá.")]
        [SerializeField] private Sprite unknownIcon;

        private const string Unknown = "?";
        private const string UnknownName = "???";
        private const string UnknownDescription = "????";

        private readonly List<RelicBookSlot> _slots = new();
        private RelicBookSlot _selected;

        public override void Show(Action callback = null)
        {
            Rebuild();

            // Không gọi base.Show: AnimateShow đặt main scale = 0, ScrollRect tính bounds sai → reset scroll trước khi tween.
            panel.SetActive(true);
            main.localScale = _originScale;
            ResetScroll();
            AnimateShow(callback);
        }

        // Mỗi lần mở cuộn về đầu danh sách. Chỉ set trục đang cuộn (set cả 2 trục sẽ kéo lệch Content).
        private void ResetScroll()
        {
            if (scrollRect == null) return;

            if (scrollRect.content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);

            scrollRect.StopMovement();
            if (scrollRect.vertical) scrollRect.verticalNormalizedPosition = 1f;
            if (scrollRect.horizontal) scrollRect.horizontalNormalizedPosition = 0f;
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
                var record = relic != null && dataManager != null ? dataManager.GetRelicRecord(relic.relicId) : null;
                if (record != null) discovered++;

                _slots[i].Bind(relic, record, unknownIcon, HandleSlotClicked);
            }

            if (progressText != null)
                progressText.SetText(ZString.Concat(discovered, "/", total, " Collected"));

            _selected = null;
            ShowDetail(null, null);
        }

        // Slot khoá đã tắt interactable nên chỉ nhận relic đã mở khoá.
        private void HandleSlotClicked(RelicBookSlot slot)
        {
            if (slot == null || slot.Relic == null) return;

            var dataManager = DataManager.Instance;
            var record = dataManager != null ? dataManager.GetRelicRecord(slot.Relic.relicId) : null;
            if (record == null) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);

            if (_selected != null) _selected.SetSelected(false);
            _selected = slot;
            slot.SetSelected(true);
            slot.SetNew(false);

            dataManager.MarkRelicSeen(slot.Relic.relicId);
            ShowDetail(slot.Relic, record);
        }

        // relic == null → trạng thái chưa chọn: icon (?), tên "???", mô tả "????", Level/Phase "?".
        private void ShowDetail(RelicDataSO relic, RelicRecord record)
        {
            bool has = relic != null && record != null;

            if (detailIcon != null)
            {
                detailIcon.sprite = has ? relic.icon : unknownIcon;
                detailIcon.enabled = detailIcon.sprite != null;
            }

            if (detailName != null)
                detailName.SetText(has ? relic.displayName : UnknownName);

            if (detailDescription != null)
                detailDescription.SetText(has ? relic.FormatBookDescription() : UnknownDescription);

            if (detailLevel != null)
            {
                if (has) detailLevel.SetText(ZString.Concat("Level ", record.levelId + 1));
                else detailLevel.SetText(ZString.Concat("Level ", Unknown));
            }

            if (detailPhase != null)
            {
                if (has) detailPhase.SetText(ZString.Concat("Phase ", record.phaseIndex + 1));
                else detailPhase.SetText(ZString.Concat("Phase ", Unknown));
            }
        }
    }
}
