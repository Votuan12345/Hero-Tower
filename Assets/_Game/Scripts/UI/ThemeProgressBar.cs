using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;
using UnityEngine.UI;

public class ThemeProgressBar : MonoBehaviour
    {
        [Header("Database")]
        [SerializeField] private ThemeDatabaseSO themeDatabase;

        [Header("Icons")]
        [SerializeField] private Image currentThemeIcon;
        [SerializeField] private Image nextThemeIcon;
        [SerializeField] private Sprite unknownSprite; 

        [Header("Dots")]
        [SerializeField] private List<ThemeDotSlot> dots; 

        [Header("Enter Tween")]
        [SerializeField] private float enterDuration = 0.3f;
        [SerializeField] private Ease enterEase = Ease.OutSine;

        private RectTransform _rectTransform;
        private Vector3 _baseScale;
        private Tween _enterTween;
        private bool _layoutCached;

        private void Awake()
        {
            CacheLayout();
        }
        
        public void Refresh(int levelId)
        {
            if (themeDatabase == null) return;

            UpdateIcons(levelId);
            UpdateDots(levelId);
        }

        private void UpdateIcons(int levelId)
        {
            var current = themeDatabase.GetCurrentTheme(levelId);
            var next    = themeDatabase.GetNextTheme(levelId);

            //currentThemeIcon.sprite = current?.icon;
            nextThemeIcon.sprite    = next != null ? next.icon : unknownSprite;
            
            bool isThemeStart = levelId % ThemeDatabaseSO.SegmentLength == 0
                                && levelId > 0;
            if (isThemeStart)
                AnimateThemeChange();
        }

        private void UpdateDots(int levelId)
        {
            int filled = themeDatabase.GetFilledDots(levelId);

            for (int i = 0; i < dots.Count; i++)
            {
                bool shouldFill = i < filled;

                bool animate = shouldFill && i == filled - 1;
                dots[i].SetFilled(shouldFill, animate);
            }
        }

        private void AnimateThemeChange()
        {
            currentThemeIcon.transform.DOKill();
            currentThemeIcon.transform
                .DOPunchScale(Vector3.one * 0.5f, 0.4f, vibrato: 6);
        }

        public void PrepareEnterTweenHidden(bool hidden = true)
        {
            CacheLayout();
            KillEnterTween();

            if (_rectTransform != null)
            {
                var hiddenScale = _baseScale;
                hiddenScale.x *= 0.01f;
                _rectTransform.localScale = hiddenScale;
            }

            if(hidden) gameObject.SetActive(false);
        }

        public void ShowImmediate()
        {
            CacheLayout();
            KillEnterTween();

            if (_rectTransform != null)
                _rectTransform.localScale = _baseScale;
        }

        public Tween PlayEnterTween()
        {
            CacheLayout();
            PrepareEnterTweenHidden(false);
            
            if(!gameObject.activeSelf) gameObject.SetActive(true);
            
            var sequence = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(gameObject);

            if (_rectTransform != null)
                sequence.Join(_rectTransform
                    .DOScale(_baseScale, enterDuration)
                    .SetEase(enterEase)
                    .SetUpdate(true));
            
            sequence.OnComplete(ShowImmediate);
            _enterTween = sequence;
            return _enterTween;
        }

        private void OnDestroy()
        {
            KillEnterTween();
            currentThemeIcon.transform.DOKill();
            nextThemeIcon.transform.DOKill();
        }

        private void CacheLayout()
        {
            if (_layoutCached) return;

            _rectTransform = GetComponent<RectTransform>();

            _baseScale = transform.localScale;
            _layoutCached = true;
        }

        private void KillEnterTween()
        {
            _enterTween?.Kill();
            _enterTween = null;
        }
    }
