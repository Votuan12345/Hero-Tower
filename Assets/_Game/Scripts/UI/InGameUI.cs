using HeroTower.Core;
using HeroTower.Events;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    public class InGameUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private ThemeProgressBar themeProgressBar;
    
        private void OnEnable()  => EventBus<LevelStartedEvent>.Subscribe(OnLevelStarted);
        private void OnDisable() => EventBus<LevelStartedEvent>.Unsubscribe(OnLevelStarted);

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