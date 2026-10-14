using Cysharp.Text;
using HeroTower.Core;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    // Relic Book ở Home — chỉ hiển thị, không dính gameplay nên không cần dừng game.
    // Relic chưa gặp hiện "?", mở khoá khi xuất hiện lần đầu trong popup.
    public class RelicBookPanel : PopupUI
    {
        [SerializeField] private RelicBookSlot slotPrefab;
        [SerializeField] private Transform slotParent;
        [SerializeField] private TextMeshProUGUI progressText;

        private readonly List<RelicBookSlot> _slots = new();

        public override void Show(Action callback = null)
        {
            Rebuild();
            base.Show(callback);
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
