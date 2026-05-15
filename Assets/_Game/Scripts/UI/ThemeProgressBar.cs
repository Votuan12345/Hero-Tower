using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;
using UnityEngine.UI;

public class ThemeProgressBar : MonoBehaviour
    {
        [Header("Database")]
        [SerializeField] private EnemyThemeDatabaseSO themeDatabase;

        [Header("Icons")]
        [SerializeField] private Image currentThemeIcon;
        [SerializeField] private Image nextThemeIcon;
        [SerializeField] private Sprite unknownSprite; 

        [Header("Dots")]
        [SerializeField] private List<ThemeDotSlot> dots; 
        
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

            currentThemeIcon.sprite = current?.icon;
            nextThemeIcon.sprite    = next != null ? next.icon : unknownSprite;
            
            bool isThemeStart = levelId % EnemyThemeDatabaseSO.SegmentLength == 0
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
                .DOPunchScale(Vector3.one * 0.5f, 0.4f, vibrato: 6)
                .SetUpdate(true);
        }

        private void OnDestroy()
        {
            currentThemeIcon.transform.DOKill();
            nextThemeIcon.transform.DOKill();
        }
    }