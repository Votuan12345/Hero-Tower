using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Item_", menuName = "HeroTower/Entities/Item")]
    public class ItemDataSO : EntityDataSO
    {
        [Header("Item Config")]
        public ItemType itemType;

        [ShowIf("@itemType != HeroTower.Shared.ItemType.Key")]  
        [Tooltip("Buff/DeBuff: +/- power. Multiplier: multiply coefficient (e.g. 2 = x2).")]
        public int value;

        [Header("Behavior")]
        [Tooltip(
            "false (default): player must tap on item to move to and collect it.\n" +
            "true: auto-collect when player passes through node — no tap needed.")]
        public bool autoCollect = false;
        
        [Header("Appearance")]
        [Tooltip("Item này đổi vũ khí player (ảnh hưởng attack anim).")]
        [HideIf("isArmor")]
        public bool isWeapon = false;

        [ShowIf("isWeapon")]
        public WeaponType weaponType = WeaponType.Unarmed;

        [Tooltip("Item này đổi giáp player (chỉ đổi costume, không đổi anim).")]
        [HideIf("isWeapon")]
        public bool isArmor = false;
    }
}
