using System.Threading;
using Coffee.UIExtensions;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class RewardResultPanel : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform content;

        [Header("Prize Display")]
        [SerializeField] private Image prizeIcon;
        [SerializeField] private TextMeshProUGUI prizeText;
        [SerializeField] private Sprite coinIcon;

        [Header("FX")]
        [SerializeField] private UIParticle fireworks;

        [Header("Interaction")]
        [SerializeField] private Button tapAnywhereButton; 

        // ─────────────────────────────────────────────────
        public async UniTask ShowAndWaitAsync(TreasurePrize prize, int delayMs, CancellationToken ct)
        {
            await UniTask.Delay(delayMs, ignoreTimeScale: true, cancellationToken: ct);
            
            if (prize.IsBooster)
            {
                prizeIcon.sprite = prize.booster.icon;
                prizeText.SetText(prize.booster.displayName);
            }
            else
            {
                prizeIcon.sprite = coinIcon;
                prizeText.SetText(ZString.Concat("+", prize.coinAmount));
            }

            // show
            panel.SetActive(true);
            content.localScale = Vector3.zero;
            fireworks?.Play();

            await content
                .DOScale(Vector3.one, 0.3f)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .WithCancellation(ct);

            // wait for tap
            var tcs = new UniTaskCompletionSource();
            tapAnywhereButton.onClick.RemoveAllListeners();
            tapAnywhereButton.onClick.AddListener(() => tcs.TrySetResult());

            await tcs.Task.AttachExternalCancellation(ct);

            Hide();
        }

        public void Hide()
        {
            fireworks?.Stop();
            content.DOKill();
            panel.SetActive(false);
        }

        private void OnDisable() => Hide();
        private void OnDestroy() => content?.DOKill();
    }
}