using System;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class TreasureSlot : MonoBehaviour
    {
        [Header("Chest")]
        [SerializeField] private GameObject chestObject;
        [SerializeField] private SkeletonGraphic chestSpine;
        [SerializeField] private string openAnimation = "anim";
        [SerializeField, Min(0.1f)] private float openAnimSpeed = 1.5f;
        [Tooltip("Tỉ lệ thời lượng anim mở chạy xong thì tắt ChestRoot, bật prizeRoot.")]
        [SerializeField, Range(0.1f, 1f)] private float openRevealAt = 1f;

        [Header("Prize Display")]
        [SerializeField] private GameObject prizeRoot;
        [SerializeField] private Image prizeIcon;
        [SerializeField] private TextMeshProUGUI prizeText;
        [SerializeField] private Graphic prizeGlow;

        [Header("Button")]
        [SerializeField] private Button button;

        public bool IsRevealed { get; private set; }
        public RectTransform ChestRect => chestObject.transform as RectTransform;

        private TreasurePrize _prize;
        private Sprite coinIcon;
        private Spine.TrackEntry _openEntry;

        public void Init(Sprite coinIcon)
        {
            this.coinIcon = coinIcon;
        }

        public void Setup(Action<TreasureSlot> onTapped)
        {
            KillTweens();
            _prize = null;
            IsRevealed = false;

            chestObject.SetActive(true);
            chestObject.transform.localScale = Vector3.one;
            chestObject.transform.localRotation = Quaternion.identity;
            FreezeChestAtStart();

            prizeRoot.SetActive(false);

            button.enabled = true;
            button.interactable = true;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onTapped?.Invoke(this));
        }

        public TreasurePrize GetPrize() => _prize;

        public async UniTask RevealAsync(TreasurePrize prize, CancellationToken ct)
        {
            _prize = prize;
            button.enabled = false;

            var chest = chestObject.transform;
            await DOTween.Sequence()
                .Append(chest.DOScale(new Vector3(1.15f, 0.85f, 1f), 0.08f).SetEase(Ease.OutQuad))
                .Append(chest.DOScale(new Vector3(0.92f, 1.1f, 1f), 0.08f).SetEase(Ease.OutQuad))
                .Append(chest.DOScale(Vector3.one, 0.12f).SetEase(Ease.OutBack))
                .Insert(0f, chest.DOShakeRotation(0.3f, new Vector3(0f, 0f, 12f), 14, 90f))
                .SetUpdate(true)
                .SetTarget(chest)
                .ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, ct);

            await PlayOpenAnimationAsync(ct);

            SetupPrizeDisplay();
            chestObject.SetActive(false);
            prizeRoot.SetActive(true);
            await PlayPrizePopAsync(ct);

            IsRevealed = true;
        }

        private void FreezeChestAtStart()
        {
            if (chestSpine == null) return;

            chestSpine.Initialize(false);
            if (chestSpine.AnimationState == null) return;

            _openEntry = chestSpine.AnimationState.SetAnimation(0, openAnimation, false);
            _openEntry.TimeScale = 0f;
            _openEntry.TrackTime = 0f;
            chestSpine.Update(0f);
        }

        private async UniTask PlayOpenAnimationAsync(CancellationToken ct)
        {
            if (chestSpine == null || _openEntry == null) return;

            _openEntry.TimeScale = openAnimSpeed;
            var waitSeconds = _openEntry.Animation.Duration * openRevealAt / openAnimSpeed;
            await UniTask.Delay(TimeSpan.FromSeconds(waitSeconds), ignoreTimeScale: true, cancellationToken: ct);
        }

        private async UniTask PlayPrizePopAsync(CancellationToken ct)
        {
            var root = prizeRoot.transform;
            var icon = prizeIcon.rectTransform;
            var text = prizeText.transform;
            var iconPos = icon.anchoredPosition;

            root.localScale = Vector3.zero;
            icon.anchoredPosition = iconPos + Vector2.down * 30f;
            text.localScale = Vector3.zero;

            var seq = DOTween.Sequence()
                .Append(root.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2.2f))
                .Join(icon.DOAnchorPos(iconPos, 0.35f).SetEase(Ease.OutBack, 2.5f))
                .Insert(0.2f, text.DOScale(1f, 0.25f).SetEase(Ease.OutBack, 3f));

            if (prizeGlow != null)
            {
                var glowColor = prizeGlow.color;
                var glow = prizeGlow.transform;
                glow.localScale = Vector3.one * 0.3f;
                prizeGlow.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0f);
                seq.Insert(0f, glow.DOScale(1.6f, 0.2f).SetEase(Ease.OutQuad))
                    .Insert(0f, prizeGlow.DOFade(1f, 0.1f))
                    .Insert(0.2f, glow.DOScale(1f, 0.3f).SetEase(Ease.InOutSine))
                    .Insert(0.2f, prizeGlow.DOFade(glowColor.a, 0.3f));
            }

            await seq.SetUpdate(true)
                .SetTarget(root)
                .ToUniTask(TweenCancelBehaviour.CompleteAndCancelAwait, ct);
        }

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

        private void KillTweens()
        {
            chestObject.transform.DOKill(true);
            prizeRoot.transform.DOKill(true);
        }

        private void OnDestroy()
        {
            chestObject.transform.DOKill();
            prizeRoot.transform.DOKill();
        }
    }
}
