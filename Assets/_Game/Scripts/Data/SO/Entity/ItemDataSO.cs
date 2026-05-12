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
    }

    [CreateAssetMenu(fileName = "Princess_", menuName = "HeroTower/Entities/Princess")]
    public class PrincessDataSO : EntityDataSO
    {
        // Princess has no combat data.
        // Power = 0, only blocks the path and is the win condition for SaveTheGirl level.
    }
}
