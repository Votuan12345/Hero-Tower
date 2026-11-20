using System;
using HeroTower.Pet;
using HeroTower.Shop;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class ShopPetCardView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [Tooltip("Nằm trong khung (parent) cố định; pet được scale cho vừa khung.")]
        [SerializeField] private SkeletonGraphic spine;
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionImage;
        [SerializeField] private TextMeshProUGUI actionText;
        [SerializeField] private GameObject coinIcon;
        [SerializeField] private Button infoButton;

        [SerializeField] private Sprite buySprite;
        [SerializeField] private Sprite equipSprite;
        [SerializeField] private Sprite equippedSprite;
        [SerializeField] private string equipText = "Equip";
        [SerializeField] private string equippedText = "Equipped";
        [Tooltip("Dùng khi chưa có sprite riêng cho nút Equipped")]
        [SerializeField] private Color equippedTint = new(0.6f, 0.6f, 0.6f, 1f);
        [Tooltip("Lề trái chữ giá khi hiện icon coin")]
        [SerializeField] private float coinIconPadding = 48f;

        private PetDataSO _pet;
        private Action<PetDataSO> _onAction;
        private Action<ShopPetCardView> _onInfo;

        public PetDataSO Pet => _pet;
        public RectTransform InfoAnchor => infoButton != null ? (RectTransform)infoButton.transform : null;

        private void Awake()
        {
            actionButton.onClick.AddListener(() => _onAction?.Invoke(_pet));
            infoButton?.onClick.AddListener(() => _onInfo?.Invoke(this));
        }

        public void Bind(PetDataSO pet, PetCardState state, string priceLabel, bool isCoinPrice,
            Action<PetDataSO> onAction, Action<ShopPetCardView> onInfo)
        {
            _onAction = onAction;
            _onInfo = onInfo;

            if (_pet != pet)
            {
                _pet = pet;
                nameText.SetText(pet.displayName);
                SetupSpine(pet);
            }

            var canBuy = state != PetCardState.Buy || !string.IsNullOrEmpty(priceLabel);
            actionButton.gameObject.SetActive(canBuy);
            var showCoinIcon = state == PetCardState.Buy && isCoinPrice && coinIcon != null;
            if (coinIcon != null) coinIcon.SetActive(showCoinIcon);
            actionText.margin = new Vector4(showCoinIcon ? coinIconPadding : 0f, 0f, 0f, 0f);
            if (actionImage != null) actionImage.color = state == PetCardState.Equipped ? equippedTint : Color.white;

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

        private void SetupSpine(PetDataSO pet)
        {
            if (spine == null) return;

            var source = pet.visualPrefab != null ? pet.visualPrefab.GetComponentInChildren<SkeletonAnimation>(true) : null;
            spine.gameObject.SetActive(source != null && source.skeletonDataAsset != null);
            if (!spine.gameObject.activeSelf) return;

            spine.skeletonDataAsset = source.skeletonDataAsset;
            spine.initialSkinName = source.initialSkinName;
            spine.startingAnimation = string.Empty;
            spine.Initialize(true);

            var idle = pet.anims.idle;
            if (!string.IsNullOrEmpty(idle) && spine.Skeleton.Data.FindAnimation(idle) != null)
            {
                spine.AnimationState.SetAnimation(0, idle, true);
                spine.Update(0f);
            }

            FitToParent();
        }

        // Pivot do MatchRectTransformWithBounds đặt ở gốc skeleton → bù offset để tâm bounds nằm giữa khung.
        private void FitToParent()
        {
            var rt = spine.rectTransform;
            if (rt.parent is not RectTransform parent || !spine.MatchRectTransformWithBounds()) return;

            var size = rt.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;

            var scale = Mathf.Min(parent.rect.width / size.x, parent.rect.height / size.y);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.localScale = new Vector3(scale, scale, 1f);
            rt.anchoredPosition = -(new Vector2(0.5f, 0.5f) - rt.pivot) * size * scale;
        }
    }
}
