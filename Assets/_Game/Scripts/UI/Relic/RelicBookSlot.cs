using System;
using HeroTower.Relic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    // Item trong scroll view Relic Book. Khoá = icon (?) + tên "???" + mô tả "????" + không nhấn được.
    public class RelicBookSlot : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private GameObject lockedRoot;
        [Tooltip("Relic đã chọn (mở khoá) nhưng chưa nhấn xem trong Book.")]
        [SerializeField] private GameObject newRoot;
        [Tooltip("Hiện khi item đang được chọn.")]
        [SerializeField] private GameObject outlineRoot;

        private const string LockedName = "???";
        private const string LockedDescription = "????";

        private RelicDataSO _relic;
        private Action<RelicBookSlot> _onClick;

        public RelicDataSO Relic => _relic;

        private void Awake()
        {
            if (button != null)
                button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);
        }

        // record == null → chưa từng chọn (khoá). unknownIcon = icon (?) dùng chung từ RelicBookPanel.
        public void Bind(RelicDataSO relic, RelicRecord record, Sprite unknownIcon, Action<RelicBookSlot> onClick)
        {
            _relic = relic;
            _onClick = onClick;

            bool unlocked = relic != null && record != null;

            if (lockedRoot != null) lockedRoot.SetActive(!unlocked);
            if (button != null) button.interactable = unlocked;

            if (icon != null)
            {
                icon.sprite = unlocked ? relic.icon : unknownIcon;
                icon.enabled = icon.sprite != null;
            }

            if (nameText != null)
                nameText.SetText(unlocked ? relic.displayName : LockedName);

            if (descriptionText != null)
                descriptionText.SetText(unlocked ? relic.FormatBookShortDescription() : LockedDescription);

            SetNew(unlocked && !record.isSeen);
            SetSelected(false);
        }

        public void SetNew(bool isNew)
        {
            if (newRoot != null) newRoot.SetActive(isNew);
        }

        public void SetSelected(bool selected)
        {
            if (outlineRoot != null) outlineRoot.SetActive(selected);
        }

        private void HandleClick() => _onClick?.Invoke(this);
    }
}
