using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    // Nút "+" trên ô coin: hiện theo cổng HUD (ẩn khi load / intro / tutorial / kết thúc màn).
    public class CoinShopEntryButton : MonoBehaviour
    {
        [SerializeField] private Button plusButton;

        private void Awake() => plusButton.onClick.AddListener(HandleClick);

        private void OnDestroy() => plusButton.onClick.RemoveListener(HandleClick);

        private void OnEnable()
        {
            EventBus<GameplayHudStateChangedEvent>.Subscribe(HandleHudStateChanged);

            var gameManager = GameManager.Instance;
            if (gameManager != null)
                plusButton.gameObject.SetActive(gameManager.HudGate.State.HudInputEnabled);
        }

        private void OnDisable() => EventBus<GameplayHudStateChangedEvent>.Unsubscribe(HandleHudStateChanged);

        private void HandleHudStateChanged(GameplayHudStateChangedEvent evt) =>
            plusButton.gameObject.SetActive(evt.State.HudInputEnabled);

        // Popup khác đang dừng game (vd. chọn Relic) thì không mở shop chồng lên.
        private void HandleClick()
        {
            if (Time.timeScale == 0f) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowCoinShopPopup();
        }
    }
}
