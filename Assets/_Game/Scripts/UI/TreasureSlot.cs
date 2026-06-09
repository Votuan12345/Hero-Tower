using System;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class TreasureSlot : MonoBehaviour
    {
        [Header("Chest")]
        [SerializeField] private Image chestImage;
        [SerializeField] private RectTransform chestRect;
        [SerializeField] private float adsOffsetY = 38f;
        
        [Header("Prize Display")]
        [SerializeField] private GameObject prizeRoot;
        [SerializeField] private Image prizeIcon;
        [SerializeField] private TextMeshProUGUI prizeText;

        [Header("Ads Visual")]
        [SerializeField] private GameObject adsObject;

        [Header("Button")]
        [SerializeField] private Button button;

        public bool IsRevealed { get; private set; }

        private TreasurePrize _prize;
        private Sprite chestClosed;
        private Sprite chestOpen;
        private Sprite coinIcon;
        
        // ─────────────────────────────────────────────────
        public void Init(Sprite chestClosed, Sprite chestOpen, Sprite coinIcon)
        {
            this.chestClosed = chestClosed;
            this.chestOpen = chestOpen;
            this.coinIcon = coinIcon;
        }
        
        public void Setup(TreasurePrize prize, Action<TreasureSlot> onTapped)
        {
            _prize      = prize;
            IsRevealed  = false;

            chestImage.sprite = chestClosed;
            chestImage.transform.localScale = Vector3.one;
            chestImage.gameObject.SetActive(true);
            prizeRoot.SetActive(false);
            SetAdsVisible(false);

            button.interactable = true;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onTapped?.Invoke(this));
        }

        public void SetInteractable(bool value) => button.interactable = value;

        public void SetAdsVisible(bool value)
        {
            bool isAdsVisible = value && !IsRevealed;
            
            if (adsObject != null)
                adsObject.SetActive(isAdsVisible);

            if (chestRect != null)
            {
                Vector3 pos = chestRect.anchoredPosition;
                pos.y = isAdsVisible ? adsOffsetY : 0f;
                chestRect.anchoredPosition = pos;
            }
        }

        public TreasurePrize GetPrize() => _prize;

        // ─────────────────────────────────────────────────
        public async UniTask RevealAsync(CancellationToken ct)
        {
            button.interactable = false;
            SetAdsVisible(false);

            // Phase 1 — chest shake
            await chestImage.transform
                .DOShakePosition(0.3f, strength: 8f, vibrato: 15, snapping: false)
                .SetUpdate(true)
                .WithCancellation(ct);

            // Phase 2 — swap sprite + punch scale
            chestImage.sprite = chestOpen;
            chestImage.transform
                .DOPunchScale(Vector3.one * 0.3f, 0.2f, vibrato: 5)
                .SetUpdate(true);

            await UniTask.Delay(250, ignoreTimeScale: true, cancellationToken: ct);

            // Phase 3 — prize appear
            SetupPrizeDisplay();
            prizeRoot.SetActive(true);
            prizeRoot.transform.localScale = Vector3.zero;
            chestImage.gameObject.SetActive(false);
            
            await prizeRoot.transform
                .DOScale(Vector3.one, 0.25f)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .WithCancellation(ct);

            IsRevealed = true;
        }

        // ─────────────────────────────────────────────────
        private void SetupPrizeDisplay()
        {
            if (_prize.IsBooster)
            {
                prizeIcon.sprite = _prize.booster.icon;
                prizeText.SetText(1);
            }
            else
            {
                prizeIcon.sprite = coinIcon;
                prizeText.SetText(ZString.Concat(_prize.coinAmount));
            }
        }

        private void OnDestroy()
        {
            chestImage.transform.DOKill();
            prizeRoot.transform.DOKill();
        }
    }
}
