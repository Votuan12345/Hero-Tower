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
        [SerializeField] private Button skipIntroButton;
        [SerializeField] private BoosterBar boosterBar;
        
        private void OnEnable() => EventBus<LevelStartedEvent>.Subscribe(OnLevelStarted);
        private void OnDisable() => EventBus<LevelStartedEvent>.Unsubscribe(OnLevelStarted);

        private void Start()
        {
            if (homeButton != null)
                homeButton.onClick.AddListener(OnClickHome);

            if (replayButton != null)
                replayButton.onClick.AddListener(OnClickReplay);

            if (skipIntroButton != null)
            {
                skipIntroButton.onClick.AddListener(OnClickSkipIntro);
            }
        }

        public void OnClickHome()
        {
            GameManager.Instance.GoHome();
        }

        public void OnClickReplay()
        {
            GameManager.Instance.RestartLevel();
        }

        public void OnClickSkipIntro()
        {
            GameManager.Instance.SkipIntro();
        }

        public void SetIntroMode(bool active)
        {
            if (homeButton != null)
                homeButton.gameObject.SetActive(!active);

            if (replayButton != null)
                replayButton.gameObject.SetActive(!active);

            if (skipIntroButton != null)
                skipIntroButton.gameObject.SetActive(active);
        }
        
        public void SetIntroFadeMode()
        {
            if (homeButton != null) homeButton.gameObject.SetActive(false);
            if (replayButton != null) replayButton.gameObject.SetActive(false);
            if (skipIntroButton != null) skipIntroButton.gameObject.SetActive(false);
        }

        public void UpdateLevelText(int levelId)
        {
            levelText.SetText($"Level {levelId + 1}");
        }

        public void SetInteractableSwordBooster(bool interactable)
        {
            boosterBar.SetInteractable(interactable, 2);
        }

        private void OnLevelStarted(LevelStartedEvent evt)
        {
            UpdateLevelText(evt.LevelId);
            themeProgressBar.Refresh(evt.LevelId);
        }

        private void OnDestroy()
        {
            if (homeButton != null)
                homeButton.onClick.RemoveListener(OnClickHome);

            if (replayButton != null)
                replayButton.onClick.RemoveListener(OnClickReplay);

            if (skipIntroButton != null)
                skipIntroButton.onClick.RemoveListener(OnClickSkipIntro);
        }
    }
}
