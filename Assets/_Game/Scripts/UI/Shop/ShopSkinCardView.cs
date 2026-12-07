using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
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

        [Header("Preview Spine (load qua Addressable khi tab Skin mở)")]
        [SerializeField] private HeroSkeletonGraphicLoader preview;
        [Tooltip("Ảnh tĩnh: hiện khi đang load hoặc skin không có modelPrefab.")]
        [SerializeField] private GameObject staticArt;
        [Tooltip("Scale skeleton trong thẻ Shop, độc lập với homeScale ở Home.")]
        [SerializeField, Min(0.01f)] private float previewScale = 1f;

        [SerializeField] private Sprite buySprite;
        [SerializeField] private Sprite equipSprite;
        [SerializeField] private Sprite equippedSprite;
        [SerializeField] private string equipText = "Equip";
        [SerializeField] private string equippedText = "Equipped";
        [Tooltip("Lề trái chữ giá khi hiện icon coin")]
        [SerializeField] private float coinIconPadding = 48f;

        private Action<HeroDataSO> _onAction;
        private CancellationTokenSource _previewCts;

        public HeroDataSO Hero => hero;

        private void Awake()
        {
            actionButton.onClick.AddListener(() => _onAction?.Invoke(hero));
        }

        private void OnEnable()
        {
            SetPreviewVisible(false);
            if (preview == null || hero == null) return;

            if(preview.Graphic != null && !preview.Graphic.UnscaledTime) preview.Graphic.UnscaledTime = true;

            _previewCts = new CancellationTokenSource();
            ShowPreviewAsync(_previewCts.Token).Forget();
        }

        private void OnDisable()
        {
            CancelPreview();
            preview?.Release();
            SetPreviewVisible(false);
        }

        private async UniTaskVoid ShowPreviewAsync(CancellationToken token)
        {
            bool shown;
            try
            {
                shown = await preview.ShowAsync(hero, previewScale, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!shown || token.IsCancellationRequested) return;
            SetPreviewVisible(true);
            SpineAnimationUtility.TryPlayLoop(preview.Graphic, hero.homeIdleAnimation);
        }

        private void SetPreviewVisible(bool visible)
        {
            if (preview != null && preview.Graphic != null) preview.Graphic.gameObject.SetActive(visible);
            if (staticArt != null) staticArt.SetActive(!visible);
        }

        private void CancelPreview()
        {
            if (_previewCts == null) return;
            _previewCts.Cancel();
            _previewCts.Dispose();
            _previewCts = null;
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
