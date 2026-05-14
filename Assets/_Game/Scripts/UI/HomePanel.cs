using HeroTower.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class HomePanel : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingButton;
        [SerializeField] private CurrencyDisplay currencyDisplay;

        private void Start()
        {
            startButton.onClick.AddListener(OnClickStart);
            settingButton.onClick.AddListener(OnClickSetting);
            
            currencyDisplay.Refresh();
        }

        private void OnClickStart()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowGameplay();

            var levelId = DataManager.Instance != null
                ? DataManager.Instance.PlayerData.CurrentLevelId
                : 0;

            GameManager.Instance?.LoadLevel(levelId);
        }

        private void OnClickSetting()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowSettingPopup();
        }

        private void OnDestroy()
        {
            startButton.onClick.RemoveListener(OnClickStart);
            settingButton.onClick.RemoveListener(OnClickSetting);
        }
    }
}