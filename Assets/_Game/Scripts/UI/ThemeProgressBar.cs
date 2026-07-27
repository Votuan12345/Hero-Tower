using System.Collections.Generic;
using System;
using Cysharp.Text;
using DG.Tweening;
using HeroTower.Level;
using HeroTower.Shared;
using TMPro;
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

        [Header("Icons")]
        [SerializeField] private Image currentThemeIcon;
        [SerializeField] private Image nextThemeIcon;
        [SerializeField] private Sprite unknownSprite; 

        [Header("Fill Amount")]
        [SerializeField] private Image fillImage; 
        [SerializeField] private TextMeshProUGUI progressTxt;
        
        private RectTransform _rectTransform;
        private LevelThemeProgressInfo _progressInfo;
        
        public void Refresh(int levelId)
        {
            var database = GameManager.Instance?.LevelDatabase;
            if (database == null)
                return;

            if (!database.TryGetThemeProgress(levelId, out var progressInfo))
                return;

            _progressInfo = progressInfo;
            UpdateIcons(progressInfo);
            SetupProgress(progressInfo);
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
        }

        private static void SetImageSprite(Image image, Sprite sprite)
        {
            if (image == null)
                return;
            
            if(image.sprite != sprite) 
                image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private void SetupProgress(LevelThemeProgressInfo progressInfo)
        {
            fillImage.fillAmount = 0f;
            progressTxt.SetText($"0/{progressInfo.SegmentLength}");
        }

        private void UpdateProgress(LevelThemeProgressInfo progressInfo)
        {
            float targetFill = (float)(progressInfo.IndexInSegment + 1) / progressInfo.SegmentLength;
            int targetIndex = progressInfo.IndexInSegment + 1;
            int segmentStart = progressInfo.SegmentStartLevelId;
            int segmentEnd = progressInfo.SegmentStartLevelId + progressInfo.SegmentLength - 1;
            int segmentLength = progressInfo.SegmentLength;
            float currentFillAmount = 0;
            Debug.Log($"[ThemeProgressBar] UpdateProgress: targetFill={targetFill}, targetIndex={targetIndex}, segmentStart={segmentStart}, segmentEnd={segmentEnd}, segmentLength={segmentLength}");
            DOTween.Kill(fillImage); 

            DOTween.To(() => currentFillAmount, x => {
                    currentFillAmount = x;
                    fillImage.fillAmount = x;
                    int displayValue = Mathf.RoundToInt(x * segmentLength);
                    progressTxt.SetText(ZString.Concat(displayValue, "/", segmentLength));
                }, targetFill, 0.3f)
                .SetDelay(0.25f)
                .SetTarget(fillImage)
                .SetEase(Ease.OutQuad);
        }

        public void EnterProgressTween()
        {
            UpdateProgress(_progressInfo);
        }

        public void ExitProgressTween()
        {
            DOTween.Kill(fillImage);
        }
        
        private void OnDisable()
        {
            ExitProgressTween();
        }
    }
