using System;
using HeroTower.Core;
using HeroTower.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class InGameUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private ThemeProgressBar themeProgressBar;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button replayButton;

        private void OnEnable() => EventBus<LevelStartedEvent>.Subscribe(OnLevelStarted);
        private void OnDisable() => EventBus<LevelStartedEvent>.Unsubscribe(OnLevelStarted);

        private void Start()
        {
            homeButton.onClick.AddListener(OnClickHome);
            replayButton.onClick.AddListener(OnClickReplay);
        }

        public void OnClickHome()
        {
            GameManager.Instance.GoHome();
        }

        public void OnClickReplay()
        {
            GameManager.Instance.RestartLevel();
        }

        public void UpdateLevelText(int levelId)
        {
            levelText.SetText($"Level {levelId + 1}");
        }

        private void OnLevelStarted(LevelStartedEvent evt)
        {
            UpdateLevelText(evt.LevelId);
            themeProgressBar.Refresh(evt.LevelId);
        }
    }
}