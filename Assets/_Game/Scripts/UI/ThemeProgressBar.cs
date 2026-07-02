using System.Collections.Generic;
using System;
using DG.Tweening;
using HeroTower.Level;
using HeroTower.Shared;
using UnityEngine;
using UnityEngine.UI;

public class ThemeProgressBar : MonoBehaviour
    {
        [Serializable]
        private sealed class LevelObjectiveView
        {
            [SerializeField] private LevelType levelType;
            [SerializeField] private GameObject root;

            public LevelType LevelType => levelType;

            public void SetVisible(bool visible)
            {
                if (root != null)
                    root.SetActive(visible);
            }
        }

        [Header("Database")]
        [SerializeField] private ThemeDatabaseSO themeDatabase;
        [SerializeField] private LevelDatabaseSO levelDatabase;

        [Header("Icons")]
        [SerializeField] private Image currentThemeIcon;
        [SerializeField] private Image nextThemeIcon;
        [SerializeField] private Sprite unknownSprite; 

        [Header("Dots")]
        [SerializeField] private List<ThemeDotSlot> dots; 

        [Header("Objective")]
        [SerializeField] private List<LevelObjectiveView> objectiveViews = new();

        [Header("Enter Tween")]
        [SerializeField] private float enterDuration = 0.3f;
        [SerializeField] private Ease enterEase = Ease.OutSine;

        private RectTransform _rectTransform;
        private Vector3 _baseScale;
        private Tween _enterTween;
        private bool _layoutCached;

        private LevelDatabaseSO ActiveLevelDatabase =>
            levelDatabase != null
                ? levelDatabase
                : GameManager.Instance != null
                    ? GameManager.Instance.LevelDatabase
                    : null;

        private void Awake()
        {
            CacheLayout();
        }
        
        public void Refresh(int levelId)
        {
            var database = ActiveLevelDatabase;
            if (database == null)
                return;

            if (!database.TryGetThemeProgress(levelId, out var progressInfo))
                return;

            UpdateIcons(progressInfo);
            UpdateDots(progressInfo);

            if (progressInfo.CurrentConfig != null)
                UpdateObjective(progressInfo.CurrentConfig.levelType);
        }

        private void UpdateIcons(LevelThemeProgressInfo progressInfo)
        {
            var current = themeDatabase != null
                ? themeDatabase.Get(progressInfo.CurrentTheme)
                : null;

            var next = themeDatabase != null && progressInfo.HasNextTheme
                ? themeDatabase.Get(progressInfo.NextTheme)
                : null;

            SetImageSprite(currentThemeIcon, current != null ? current.icon : unknownSprite);
            SetImageSprite(nextThemeIcon, next != null ? next.icon : unknownSprite);

            if (progressInfo.IsFirstLevelOfTheme && progressInfo.SegmentStartLevelId > 0)
                AnimateThemeChange();
        }

        private void UpdateDots(LevelThemeProgressInfo progressInfo)
        {
            if (dots == null || dots.Count == 0)
                return;

            int filled = CalculateFilledDots(progressInfo, dots.Count);
            for (int i = 0; i < dots.Count; i++)
            {
                var dot = dots[i];
                if (dot == null)
                    continue;

                bool shouldFill = i < filled;

                bool animate = shouldFill && i == filled - 1;
                dot.SetFilled(shouldFill, animate);
            }
        }

        private static int CalculateFilledDots(LevelThemeProgressInfo progressInfo, int dotCount)
        {
            dotCount = Mathf.Max(0, dotCount);
            if (dotCount == 0)
                return 0;

            if (!progressInfo.HasNextTheme)
                return dotCount;

            float progress = (progressInfo.IndexInSegment + 1f) / Mathf.Max(1, progressInfo.SegmentLength);
            return Mathf.Clamp(Mathf.CeilToInt(progress * dotCount), 1, dotCount);
        }

        private void UpdateObjective(LevelType levelType)
        {
            if (objectiveViews == null)
                return;

            foreach (var view in objectiveViews)
                view?.SetVisible(view.LevelType == levelType);
        }

        private static void SetImageSprite(Image image, Sprite sprite)
        {
            if (image == null)
                return;

            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private void AnimateThemeChange()
        {
            if (currentThemeIcon == null)
                return;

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

            if (currentThemeIcon != null)
                currentThemeIcon.transform.DOKill();

            if (nextThemeIcon != null)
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
