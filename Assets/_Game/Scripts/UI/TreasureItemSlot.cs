using HeroTower.Entities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class TreasureItemSlot : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI nameText;

        public void Setup(ItemDataSO data)
        {
            if (data == null) return;
            iconImage.sprite  = data.icon;
            nameText.SetText(data.displayName);
        }
    }
}