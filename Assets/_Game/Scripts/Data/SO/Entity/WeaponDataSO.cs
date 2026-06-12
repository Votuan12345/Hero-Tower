using System.Collections.Generic;
using DG.Tweening;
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

        [Header("Arrow Sprite")]
        public Sprite arrowSprite;
        
        [Header("Attack Sequence")]
        public WeaponAttackSequence attackA = new();
        public WeaponAttackSequence attackB = new();

        public WeaponAttackSequence GetAttackSequence(bool isAttackA) => isAttackA ? attackA : attackB;
        
        public string GetSkinNameOrDefault()
        {
            return string.IsNullOrWhiteSpace(skinName)
                ? GetDefaultSkinName(weaponType)
                : skinName;
        }
        
        public static string GetDefaultSkinName(WeaponType weaponsType)
        {
            return weaponsType switch
            {
                WeaponType.Bow => "weapon/bow_1",
                WeaponType.Sword => "weapon/sword_1",
                _ => "weapon/unarmed"
            };
        }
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

        [Tooltip("Optional: di chuyển model local trong step này. Dùng cho attack đặc biệt, root Player không di chuyển.")]
        public WeaponAttackMotion motion = new();

        [Tooltip("Fallback nếu animation không tìm thấy duration từ Spine.")]
        public float fallbackDuration = 0.4f;
    }

    [System.Serializable]
    public class WeaponAttackMotion
    {
        public bool enabled;

        [HideIf(nameof(Hide))]
        [Tooltip("Delay tính từ lúc animation step bắt đầu.")]
        public float delay;

        [HideIf(nameof(Hide))]
        [Tooltip("Đích localPosition của model, tính từ vị trí model lúc bắt đầu attack.")]
        public Vector3 localPosition;

        [HideIf(nameof(Hide))]
        public float duration = 0.1f;

        [HideIf(nameof(Hide))]
        public Ease ease = Ease.OutQuad;

        [HideIf(nameof(Hide))]
        [Tooltip("Bật nếu step phải chờ tween xong rồi mới chuyển step tiếp theo.")]
        public bool waitForComplete;

        private bool Hide => !enabled;
    }

    [System.Serializable]
    public class WeaponAttackVFXEvent
    {
        public GameObject vfxPrefab;
        public Vector3 offset;
        public float delay;

        [Tooltip("Tắt VFX khi animation step hiện tại kết thúc. Hữu ích cho Trail/Beam/Loop VFX.")]
        public bool disableOnStepEnd;

        [Tooltip("0 = không tự tắt. > 0 thì VFX tự tắt sau số giây này, tính từ lúc được bật.")]
        public float autoDisableAfter;
    }

    [System.Serializable]
    public class WeaponVFXConfig
    {
        public GameObject vfxPrefab;
        public Vector3 offset;
        public float delay;
    }
}
