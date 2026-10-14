using HeroTower.Relic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class RelicBookSlot : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [Tooltip("Hiện thêm khi relic chưa từng xuất hiện (để trống được).")]
        [SerializeField] private GameObject lockedRoot;

        private const string LockedDescription = "???";

        // Icon + tên luôn hiện; chưa mở khoá thì mô tả = "???".
        public void Bind(RelicDataSO relic, bool discovered)
        {
            bool unlocked = discovered && relic != null;

            if (lockedRoot != null) lockedRoot.SetActive(!unlocked);

            if (icon != null)
            {
                icon.sprite = relic != null ? relic.icon : null;
                icon.enabled = icon.sprite != null;
            }

            if (nameText != null)
            {
                nameText.gameObject.SetActive(true);
                nameText.SetText(relic != null ? relic.displayName : string.Empty);
            }

            if (descriptionText != null)
            {
                descriptionText.gameObject.SetActive(true);
                descriptionText.SetText(unlocked ? relic.FormatBookDescription() : LockedDescription);
            }
        }
    }
}
