using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

    public class ItemUnlockProgressUI : MonoBehaviour
    {
        [Header("Progress UI")]
        [SerializeField] private GameObject progressRoot;   
        [SerializeField] private Image itemIcon;
        [SerializeField] private Image progressBar;         
        [SerializeField] private TextMeshProUGUI progressText; 
        [SerializeField] private TextMeshProUGUI itemNameText;

        [Header("Fallback khi hết item")]
        [SerializeField] private GameObject iconWinRoot;  

        [Header("Animation")]
        [SerializeField] private float delayBeforeAnimate = 0.5f;
        [SerializeField] private float animDuration = 0.5f;

        // ─── Public API ──────────────────────────────────────────────────────────
        
        public void Setup(int currentLevel, ItemUnlockDatabaseSO database, CancellationToken token)
        {
            if (database == null)
            {
                ShowFallback();
                return;
            }

            var target = database.GetCurrentProgressItem(currentLevel);

            if (target == null)
            {
                ShowFallback();
                return;
            }

            float progress = database.GetProgress(target, currentLevel);
            ShowProgress(target, progress, currentLevel, token).Forget();
        }

        // ─── Internal ────────────────────────────────────────────────────────────

        private async UniTaskVoid ShowProgress(
            ItemUnlockEntry target,
            float progress,
            int currentLevel,
            CancellationToken token)
        {
            // Setup UI
            progressRoot.SetActive(true);
            iconWinRoot.SetActive(false);

            itemIcon.sprite = target.item.icon;
            progressBar.sprite = target.item.icon;
            
            itemNameText?.SetText(target.item.displayName);

            bool isJustUnlocked = currentLevel >= target.unlockAtLevel;
            
            progressBar.fillAmount = 1f;
            progressText.SetText("0%");

            try
            {
                await UniTask.Delay(
                    System.TimeSpan.FromSeconds(delayBeforeAnimate),
                    ignoreTimeScale: true,
                    cancellationToken: token);

                if (isJustUnlocked)
                    await AnimateToUnlocked(token);
                else
                    await AnimateToProgress(progress, token);
            }
            catch (System.OperationCanceledException) { }
        }

        private async UniTask AnimateToProgress(float targetProgress, CancellationToken token)
        {
            int targetPercent = Mathf.RoundToInt(targetProgress * 100f);
            float current = 0f;

            var fillTween = progressBar
                .DOFillAmount(1- targetProgress, animDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);

            var textTween = DOTween
                .To(() => current,
                    x =>
                    {
                        current = x;
                        progressText.SetText(ZString.Concat(Mathf.RoundToInt(current), "%"));
                    },
                    targetPercent,
                    animDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);

            await DOTween.Sequence()
                .Join(fillTween)
                .Join(textTween)
                .SetUpdate(true)
                .ToUniTask(cancellationToken: token);

            progressText.SetText($"{targetPercent}%");
        }

        private async UniTask AnimateToUnlocked(CancellationToken token)
        {
            // Animate fill lên 100%
            await progressBar
                .DOFillAmount(0f, animDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .ToUniTask(cancellationToken: token);

            progressText.SetText("100%");
            
            await UniTask.Delay(
                System.TimeSpan.FromSeconds(0.3f),
                ignoreTimeScale: true,
                cancellationToken: token);

            // Pulse icon
            itemIcon.transform.DOKill();
            itemIcon.transform
                .DOPunchScale(Vector3.one * 0.4f, 0.3f, vibrato: 6)
                .SetUpdate(true);

            progressText.SetText("UNLOCKED!");
            
            await UniTask.Delay(
                System.TimeSpan.FromSeconds(0.3f),
                ignoreTimeScale: true,
                cancellationToken: token);
            
            progressText.SetText(string.Empty);
        }

        private void ShowFallback()
        {
            progressRoot.SetActive(false);
            iconWinRoot.SetActive(true);
        }

        private void OnDestroy()
        {
            progressBar.DOKill();
            itemIcon.transform.DOKill();
        }
    }