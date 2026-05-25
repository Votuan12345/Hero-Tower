using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Weapon_", menuName = "HeroTower/Weapon/Weapon Data")]
    public class WeaponDataSO : ScriptableObject
    {
        [Header("Identity")]
        public WeaponType weaponType;
        public WeaponTier tier;

        [Header("Skin")]
        [Tooltip("Tên skin trong Spine, ví dụ: weapon/bow_1, weapon/sword_2")]
        public string skinName;

        [Header("Combat VFX")]
        [Tooltip("GameObject VFX bật khi attack. Null = không có VFX.")]
        [Header("Combat VFX")]
        public WeaponVFXConfig vfxAttackA; 
        public WeaponVFXConfig vfxAttackB; 
    }
    
    [System.Serializable]
    public class WeaponVFXConfig
    {
        public GameObject vfxPrefab;
        public Vector3 offset;
        public float delay; 
    }

}