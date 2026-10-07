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
        [Tooltip("Hiển thị \"?\" khi relic chưa từng xuất hiện.")]
        [SerializeField] private GameObject lockedRoot;

        public void Bind(RelicDataSO relic, bool discovered)
        {
            bool show = discovered && relic != null;

            if (lockedRoot != null) lockedRoot.SetActive(!show);

            if (icon != null)
            {
                icon.sprite = show ? relic.icon : null;
                icon.enabled = show && icon.sprite != null;
            }

            if (nameText != null)
            {
                nameText.gameObject.SetActive(show);
                nameText.SetText(show ? relic.displayName : string.Empty);
            }

            if (descriptionText != null)
            {
                descriptionText.gameObject.SetActive(show);
                descriptionText.SetText(show ? relic.FormatBookDescription() : string.Empty);
            }
        }
    }
}
