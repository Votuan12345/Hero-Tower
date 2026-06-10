using System.Collections.Generic;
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

        [Header("Attack Sequence")]
        public WeaponAttackSequence attackA = new();
        public WeaponAttackSequence attackB = new();

        [Header("Combat VFX")]
        [InfoBox("Legacy fallback. Weapon mới nên setup VFX trong Attack Sequence.")]
        [Tooltip("GameObject VFX bật khi attack. Null = không có VFX.")]
        public WeaponVFXConfig vfxAttackA;
        public WeaponVFXConfig vfxAttackB;

        public WeaponAttackSequence GetAttackSequence(bool isAttackA) => isAttackA ? attackA : attackB;
    }

    [System.Serializable]
    public class WeaponAttackSequence
    {
        public List<WeaponAttackStep> steps = new();

        public bool HasSteps => steps != null && steps.Count > 0;
    }

    [System.Serializable]
    public class WeaponAttackStep
    {
        [Tooltip("Tên animation Spine sẽ chạy ở step này.")]
        public string animationName;

        [Tooltip("Các VFX bật theo delay tính từ lúc animation step bắt đầu.")]
        public List<WeaponAttackVFXEvent> vfxEvents = new();

        [Tooltip("Fallback nếu animation không tìm thấy duration từ Spine.")]
        public float fallbackDuration = 0.4f;
    }

    [System.Serializable]
    public class WeaponAttackVFXEvent
    {
        public GameObject vfxPrefab;
        public Vector3 offset;
        public float delay;
    }

    [System.Serializable]
    public class WeaponVFXConfig
    {
        public GameObject vfxPrefab;
        public Vector3 offset;
        public float delay;
    }
}
