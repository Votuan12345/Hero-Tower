using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class OffscreenIndicatorItem : MonoBehaviour
    {
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI powerText;

        public RectTransform RectTransform
        {
            get
            {
                if (rectTransform == null)
                    rectTransform = transform as RectTransform;
                return rectTransform;
            }
        }

        private void Reset()
        {
            rectTransform = transform as RectTransform;
            iconImage = GetComponentInChildren<Image>(true);
            powerText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        public void Setup(Sprite icon, Sprite fallbackIcon, int power)
        {
            if (iconImage != null)
            {
                iconImage.sprite = icon != null ? icon : fallbackIcon;
                iconImage.enabled = iconImage.sprite != null;
            }

            if (powerText != null)
                powerText.SetText(power > 0 ? power.ToString() : string.Empty);
        }

        public void SetAnchoredPosition(Vector2 position)
        {
            RectTransform.anchoredPosition = position;
        }

        public void SetDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.0001f)
                direction = Vector2.down;

            var angle = Vector2.SignedAngle(Vector2.down, direction.normalized);
            RectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
