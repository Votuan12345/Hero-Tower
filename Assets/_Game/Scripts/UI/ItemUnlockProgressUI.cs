using System.Threading;
using Coffee.UIExtensions;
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
        [SerializeField] private UIParticle magicStar;
        
        [Header("Fallback khi hết item")]
        [SerializeField] private GameObject iconWinRoot;  

        [Header("Animation")]
        [SerializeField] private float delayBeforeAnimate = 0.5f;
        [SerializeField] private float animDuration = 0.5f;

        private float _targetProgress;
        private bool _isJustUnlocked;
        private bool _canAnimate;
        private bool _hasInitialIconScale;
        private Vector3 _initialIconScale;

        // ─── Public API ──────────────────────────────────────────────────────────
        public void Prepare(int currentLevel, ItemUnlockDatabaseSO database)
        {
            CacheInitialIconScale();
            StopAll();
            _canAnimate = false;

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

            _targetProgress = database.GetProgress(target, currentLevel);
            _isJustUnlocked = currentLevel >= target.unlockAtLevel;

            progressRoot.SetActive(true);
            iconWinRoot.SetActive(false);

            itemIcon.sprite = target.item.icon;
            progressBar.sprite = target.item.icon;
            itemNameText?.SetText(target.item.displayName);

            progressBar.fillAmount = 1f;
            progressText.SetText("0%");
            itemIcon.transform.localScale = _initialIconScale;
            _canAnimate = true;
        }

        public async UniTask PlayAnimationAsync(CancellationToken token)
        {
            if (!_canAnimate) return;
            _canAnimate = false;

            await UniTask.Delay(
                System.TimeSpan.FromSeconds(delayBeforeAnimate),
                ignoreTimeScale: true,
                cancellationToken: token);

            if (_isJustUnlocked)
                await AnimateToUnlocked(token);
            else
                await AnimateToProgress(_targetProgress, token);
        }

        // ─── Internal ────────────────────────────────────────────────────────────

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
                .SetUpdate(true)
                .SetTarget(this);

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

            progressText.SetText("UNLOCKED!");
            SetParticleActive(magicStar, true);
            
            // Pulse icon
            itemIcon.transform.DOKill();
            await itemIcon.transform
                .DOPunchScale(Vector3.one * 0.4f, 0.3f, vibrato: 6)
                .SetUpdate(true).ToUniTask(cancellationToken: token);
            
            progressText.SetText(string.Empty);
        }

        private void ShowFallback()
        {
            _canAnimate = false;
            progressRoot.SetActive(false);
            iconWinRoot.SetActive(true);
            SetParticleActive(magicStar, true);
        }

        private void CacheInitialIconScale()
        {
            if (_hasInitialIconScale || itemIcon == null) return;

            _initialIconScale = itemIcon.transform.localScale;
            _hasInitialIconScale = true;
        }

        public void StopAll()
        {
            _canAnimate = false;
            DOTween.Kill(this);
            progressBar?.DOKill();

            if (itemIcon != null)
            {
                itemIcon.transform.DOKill();
                if (_hasInitialIconScale)
                    itemIcon.transform.localScale = _initialIconScale;
            }
            
            SetParticleActive(magicStar, false);
        }
        
        private static void SetParticleActive(UIParticle particle, bool active)
        {
            if (particle == null) return;

            if(particle.gameObject.activeSelf != active) 
                particle.gameObject.SetActive(active);
            
            if (!active) return;
            
            if (particle.raycastTarget)
                particle.raycastTarget = false;
        }
    }
