using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    // Nút mở CurrentRelicsPanel. Ẩn/hiện do CurrentRelicsPanel điều khiển
    // (hiện khi relic system bật và panel đang đóng, kể cả chưa có relic).
    public class RelicTabButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private CurrentRelicsPanel panel;
        [SerializeField] private RectTransform flyTarget;

        public RectTransform FlyTarget => flyTarget != null ? flyTarget : (RectTransform)transform;

        private void Awake()
        {
            if (button != null)
                button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null) button.interactable = interactable;
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
                gameObject.SetActive(visible);
        }

        private void HandleClick()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            panel?.Open();
        }
    }
}
