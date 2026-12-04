using System;
using HeroTower.Hero;
using HeroTower.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class ShopSkinCardView : MonoBehaviour
    {
        [Tooltip("Skin của thẻ này (thẻ đặt sẵn theo art, không sinh từ database).")]
        [SerializeField] private HeroDataSO hero;
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionImage;
        [SerializeField] private TextMeshProUGUI actionText;
        [SerializeField] private GameObject coinIcon;

        [SerializeField] private Sprite buySprite;
        [SerializeField] private Sprite equipSprite;
        [SerializeField] private Sprite equippedSprite;
        [SerializeField] private string equipText = "Equip";
        [SerializeField] private string equippedText = "Equipped";
        [Tooltip("Lề trái chữ giá khi hiện icon coin")]
        [SerializeField] private float coinIconPadding = 48f;

        private Action<HeroDataSO> _onAction;

        public HeroDataSO Hero => hero;

        private void Awake()
        {
            actionButton.onClick.AddListener(() => _onAction?.Invoke(hero));
        }

        public void Bind(PetCardState state, string priceLabel, bool isCoinPrice, bool canBuy, Action<HeroDataSO> onAction)
        {
            _onAction = onAction;

            actionButton.interactable = state != PetCardState.Buy || canBuy;
            var showCoinIcon = state == PetCardState.Buy && isCoinPrice && coinIcon != null;
            if (coinIcon != null) coinIcon.SetActive(showCoinIcon);
            actionText.margin = new Vector4(showCoinIcon ? coinIconPadding : 0f, 0f, 0f, 0f);

            switch (state)
            {
                case PetCardState.Buy:
                    actionText.SetText(priceLabel ?? string.Empty);
                    SetButtonSprite(buySprite);
                    break;
                case PetCardState.Equip:
                    actionText.SetText(equipText);
                    SetButtonSprite(equipSprite);
                    break;
                default:
                    actionText.SetText(equippedText);
                    SetButtonSprite(equippedSprite);
                    break;
            }
        }

        private void SetButtonSprite(Sprite sprite)
        {
            if (actionImage != null && sprite != null) actionImage.sprite = sprite;
        }
    }
}
