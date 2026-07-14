using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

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
        [HideIf(nameof(IsHideArrowSprite))]
        public Sprite arrowSprite;

        [Header("Attack Sequence")]
        public WeaponAttackSequence attackA = new();
        public WeaponAttackSequence attackB = new();
        
        [HideIf(nameof(IsHideArrowSprite))]
        public ArrowIconTranform arrowIconInAttackA;
        [HideIf(nameof(IsHideArrowSprite))]
        public ArrowIconTranform arrowIconInAttackB;
        
        public WeaponAttackSequence GetAttackSequence(bool isAttackA) => isAttackA ? attackA : attackB;

        private bool IsHideArrowSprite => weaponType != WeaponType.Bow;

#if UNITY_EDITOR
        private static string _attackSequenceClipboardJson;

        [Button("Copy Attack A"), BoxGroup("Clipboard")]
        private void CopyAttackA() => CopyAttackSequence(attackA);

        [Button("Paste To Attack A"), BoxGroup("Clipboard")]
        private void PasteToAttackA() => PasteAttackSequence(ref attackA, "Paste Attack A");

        [Button("Copy Attack B"), BoxGroup("Clipboard")]
        private void CopyAttackB() => CopyAttackSequence(attackB);

        [Button("Paste To Attack B"), BoxGroup("Clipboard")]
        private void PasteToAttackB() => PasteAttackSequence(ref attackB, "Paste Attack B");

        private static void CopyAttackSequence(WeaponAttackSequence sequence)
        {
            _attackSequenceClipboardJson = EditorJsonUtility.ToJson(sequence ?? new WeaponAttackSequence());
        }

        private void PasteAttackSequence(ref WeaponAttackSequence target, string undoName)
        {
            if (string.IsNullOrEmpty(_attackSequenceClipboardJson))
            {
                Debug.LogWarning("[WeaponDataSO] No copied attack sequence to paste.");
                return;
            }

            Undo.RecordObject(this, undoName);
            var pasted = new WeaponAttackSequence();
            EditorJsonUtility.FromJsonOverwrite(_attackSequenceClipboardJson, pasted);
            target = pasted;
            EditorUtility.SetDirty(this);
        }

        [Button]
        private void SetShakeHitEvent(float value)
        {
            SetShakeHitEventByAttack(attackA, value);
            SetShakeHitEventByAttack(attackB, value);
            
            UnityEditor.EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        private void SetShakeHitEventByAttack(WeaponAttackSequence attackSequence, float value)
        {
            foreach (var step in attackSequence.steps)
            {
                if(step == null) continue;
                foreach (var hitEvent in step.hitEvents)
                {
                    if (hitEvent.shakeCamera)
                    {
                        hitEvent.shakeForce = value;
                    }
                }
            }
            
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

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
                WeaponType.Sword_God => "weapon/sword_god",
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

        [Tooltip("Cac moc goi hurt/feedback cho target, tinh tu luc animation step bat dau.")]
        public List<AttackHitEvent> hitEvents = new();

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
        public WeaponAttackMotionMode mode = WeaponAttackMotionMode.Tween;

        [HideIf(nameof(Hide))]
        [Tooltip("Delay tính từ lúc animation step bắt đầu.")]
        public float delay;

        [HideIf(nameof(HideLocalPosFields))]
        [Tooltip("Đích localPosition của model, tính từ vị trí model lúc bắt đầu attack.")]
        public Vector3 localPosition;

        [HideIf(nameof(HideTweenFields))]
        public float duration = 0.1f;

        [HideIf(nameof(HideTweenFields))]
        public Ease ease = Ease.OutQuad;

        [HideIf(nameof(HideTeleportFields))]
        [Tooltip("Thời gian ẩn model trước khi set thẳng tới localPosition.")]
        public float hiddenDuration = 0.1f;

        [HideIf(nameof(HideStopFields))] 
        [Tooltip("Thời gian dừng anim")]
        public float stopDuration = 0.1f;
        
        [HideIf(nameof(Hide))]
        [Tooltip("Bật nếu motion phải chạy xong trước khi animationName của step này bắt đầu.")]
        public bool waitBeforeAnimation;

        [HideIf(nameof(Hide))]
        [Tooltip("Bật nếu step phải chờ tween xong rồi mới chuyển step tiếp theo.")]
        public bool waitForComplete;

        [HideIf(nameof(Hide))]
        [Tooltip("VFX chay theo timeline cua motion/teleport, khong doi animation step bat dau.")]
        public List<WeaponAttackVFXEvent> vfxEvents = new();

        private bool Hide => !enabled;
        private bool HideTweenFields => Hide || mode != WeaponAttackMotionMode.Tween;
        private bool HideTeleportFields => Hide || mode != WeaponAttackMotionMode.Teleport;
        private bool HideStopFields => Hide || mode != WeaponAttackMotionMode.Stop;
        private bool HideLocalPosFields => Hide || mode == WeaponAttackMotionMode.Stop;
    }

    public enum WeaponAttackMotionMode
    {
        Tween,
        Teleport,
        Stop
    }

    [System.Serializable]
    public class AttackHitEvent
    {
        public const float DefaultDelay = 0.4f;

        [Min(0f)]
        [Tooltip("Delay tinh tu luc animation/step bat dau.")]
        public float delay = DefaultDelay;

        [Tooltip("Bat neu hit nay lam target chay hurt reaction.")]
        public bool playTargetHurt = true;

        [Tooltip("Player attack: rung camera khi enemy bi hit.")]
        public bool shakeCamera;

        [Min(0f), HideIf(nameof(HideShakeForce))]
        public float shakeForce = 0.55f;

        [Tooltip("Hit Vfx")]
        public GameObject hitVfxPrefab;
        
        private bool HideShakeForce => !shakeCamera;
    }

    [System.Serializable]
    public class WeaponAttackVFXEvent
    {
        public GameObject vfxPrefab;
        public Vector3 offset;
        public float delay;
        public Vector3 localRotation;
        public Vector3 localScale = Vector3.one;

        [Tooltip("Tắt VFX khi animation step hiện tại kết thúc. Hữu ích cho Trail/Beam/Loop VFX.")]
        public bool disableOnStepEnd;

        [Tooltip("0 = không tự tắt. > 0 thì VFX tự tắt sau số giây này, tính từ lúc được bật.")]
        public float autoDisableAfter;
    }

    [System.Serializable]
    public class ArrowIconTranform
    {
        public Vector3 localPosition;
        public Vector3 localRotation;
        public Vector3 localScale = Vector3.one;
    }
}
