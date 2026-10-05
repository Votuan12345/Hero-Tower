using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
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

        private void HandleClick()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            panel?.Toggle();
        }
    }
}
