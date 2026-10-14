using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;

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

        [ShowIf("@itemType == HeroTower.Shared.ItemType.DeBuff")]
        [Tooltip("Bẫy bom → Boom Master đảo dấu như bom Bomber, tính mechanic Bomb (kể cả quét phase kế).")]
        public bool isBombTrap;

        [Header("Addressables")]
        [Tooltip("Optional runtime prefab loaded through Addressables. Leave empty to use the base prefab field.")]
        public AssetReferenceGameObject addressablePrefab;
        
        [Header("Appearance")]
        [Tooltip("Null = không phải weapon")]
        [HideIf(nameof(HideWeaponData))]
        public WeaponDataSO weaponData;

        [Tooltip("Null = khong phai skin")]
        [HideIf(nameof(HideSkinData))]
        public SkinDataSO skinData;
        
        public bool IsWeapon => weaponData != null;
        public bool IsSkin => skinData != null;
        public bool IsEquipment => IsWeapon || IsSkin;
        public bool HasAddressablePrefab => addressablePrefab != null && addressablePrefab.RuntimeKeyIsValid();

        private bool HideWeaponData => IsSkin;
        private bool HideSkinData => IsWeapon;
        private bool HideArmorFlag => IsWeapon || IsSkin;
    }
}
