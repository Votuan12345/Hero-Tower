using System;
using HeroTower.Hero;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class HeroItemView : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI rankText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private GameObject lockedRoot;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionText;
        [SerializeField] private string equipText = "Chọn";
        [SerializeField] private string equippedText = "Đang dùng";

        private HeroDataSO _data;
        private Action<HeroDataSO> _onEquip;

        private void Awake() => actionButton.onClick.AddListener(HandleClick);

        private void OnDestroy() => actionButton.onClick.RemoveListener(HandleClick);

        public void Bind(HeroDataSO data, bool owned, bool equipped, Action<HeroDataSO> onEquip)
        {
            _data = data;
            _onEquip = onEquip;

            if (iconImage != null)
            {
                iconImage.sprite = data.icon;
                iconImage.enabled = data.icon != null;
            }

            nameText.SetText(data.displayName);
            rankText?.SetText(data.rank);
            priceText?.SetText(data.priceLabel);

            if (lockedRoot != null) lockedRoot.SetActive(!owned);
            actionButton.gameObject.SetActive(owned);
            actionButton.interactable = !equipped;
            actionText?.SetText(equipped ? equippedText : equipText);
        }

        private void HandleClick() => _onEquip?.Invoke(_data);
    }
}
