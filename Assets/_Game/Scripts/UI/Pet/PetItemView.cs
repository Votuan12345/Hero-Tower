using System;
using Cysharp.Text;
using HeroTower.Pet;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class PetItemView : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI rankText;
        [SerializeField] private TextMeshProUGUI talentText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private GameObject lockedRoot;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionText;
        [SerializeField] private string equipText = "Trang bị";
        [SerializeField] private string unequipText = "Bỏ trang bị";

        private PetDataSO _data;
        private bool _equipped;
        private Action<PetDataSO> _onEquip;
        private Action _onUnequip;

        private void Awake() => actionButton.onClick.AddListener(HandleClick);

        private void OnDestroy() => actionButton.onClick.RemoveListener(HandleClick);

        public void Bind(PetDataSO data, bool owned, bool equipped, Action<PetDataSO> onEquip, Action onUnequip)
        {
            _data = data;
            _equipped = equipped;
            _onEquip = onEquip;
            _onUnequip = onUnequip;

            if (iconImage != null)
            {
                iconImage.sprite = data.icon;
                iconImage.enabled = data.icon != null;
            }

            nameText.SetText(data.displayName);
            rankText?.SetText(data.rank.ToString());
            talentText?.SetText(ZString.Concat(data.talentName, ": ", data.talentDescription));
            priceText?.SetText(data.priceLabel);

            if (lockedRoot != null) lockedRoot.SetActive(!owned);
            actionButton.gameObject.SetActive(owned);
            actionText?.SetText(equipped ? unequipText : equipText);
        }

        private void HandleClick()
        {
            if (_equipped) _onUnequip?.Invoke();
            else _onEquip?.Invoke(_data);
        }
    }
}
