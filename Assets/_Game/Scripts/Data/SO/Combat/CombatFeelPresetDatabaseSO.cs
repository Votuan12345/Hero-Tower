using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Camera;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Core
{
    public enum CombatFeelSequenceType
    {
        Combo,
        DivineSword,
        RapidShot,
        HeavySlam
    }

    public enum DeathLaunchMode
    {
        None,
        Slide,
        Jump,
        Crush
    }

    [System.Serializable]
    public class DeathLaunchSettings
    {
        [Tooltip("None = giữ knockback nảy về như cũ. Slide = trượt lùi. Jump = hất văng lên. Crush = ép dẹt tại chỗ rồi nảy về.")]
        public DeathLaunchMode mode = DeathLaunchMode.None;

        [ShowIf(nameof(IsMoveMode)), Min(0f), Tooltip("Quãng bị hất theo trục ngang, nhân với EnemyDataSO.deathLaunchMultiplier.")]
        public float distance = 1.5f;

        [ShowIf(nameof(IsJumpMode)), Min(0f), Tooltip("Độ cao cú hất, nhân với EnemyDataSO.deathLaunchMultiplier.")]
        public float height = 1f;

        [ShowIf(nameof(IsCrushMode)), Min(0.01f), Tooltip("Scale X lúc bị ép (1 = không đổi).")]
        public float crushScaleX = 1.3f;

        [ShowIf(nameof(IsCrushMode)), Min(0.01f), Tooltip("Scale Y lúc bị ép (1 = không đổi).")]
        public float crushScaleY = 0.5f;

        [ShowIf(nameof(HasLaunch)), Min(0.01f)]
        public float duration = 0.35f;

        [ShowIf(nameof(HasLaunch))]
        public Ease ease = Ease.OutQuad;

        public bool HasLaunch => mode != DeathLaunchMode.None;
        private bool IsMoveMode => mode is DeathLaunchMode.Slide or DeathLaunchMode.Jump;
        private bool IsJumpMode => mode == DeathLaunchMode.Jump;
        private bool IsCrushMode => mode == DeathLaunchMode.Crush;
    }

    [System.Serializable]
    public class CombatFeelPreset
    {
        public CameraShakeType shakeType = CameraShakeType.None;

        [Min(0f), Tooltip("0 = không hitstop cho preset này.")]
        public float hitStopDuration;

        [Min(0f), Tooltip("0 = dùng khoảng cách knockback mặc định của entity nhận đòn.")]
        public float knockbackDistance;

        [Min(0f), Tooltip("0 = dùng thời lượng knockback mặc định của entity nhận đòn.")]
        public float knockbackDuration;

        [Tooltip("Chỉ dùng cho đòn kết liễu (finisher). AttackHitEvent có overrideDeathLaunch sẽ thay thế giá trị này.")]
        public DeathLaunchSettings deathLaunch = new();
    }

    [System.Serializable]
    public class CombatFeelSpecialEntry
    {
        public CombatFeelSequenceType type;
        public CombatFeelPreset preset = new();
    }

    [CreateAssetMenu(fileName = "CombatFeel_", menuName = "HeroTower/Combat/Combat Feel Preset Database")]
    public class CombatFeelPresetDatabaseSO : ScriptableObject
    {
        [Header("Combo (theo thứ tự hit: [0]=Hit1, [1]=Hit2, [2]=Hit3...)")]
        [Tooltip("Nếu chuỗi có nhiều hit hơn danh sách này, các hit dư dùng lại preset CUỐI CÙNG trong danh sách.")]
        public List<CombatFeelPreset> comboHitPresets = new();

        [Tooltip("Preset riêng cho đòn cuối cùng (killing hit) của chuỗi combo, luôn dùng preset này bất kể vị trí/độ dài chuỗi.")]
        public CombatFeelPreset finisherPreset = new();

        [Header("Special (theo type, không theo index)")]
        public List<CombatFeelSpecialEntry> specialPresets = new();

        [Header("Power Drain")]
        [Range(0f, 1f), Tooltip("Tổng phần power hiển thị bị trừ bởi các đòn trước đòn cuối. Đòn cuối luôn trừ nốt về 0.")]
        public float powerDrainComboShare = 0.55f;

        public CombatFeelPreset GetPreset(CombatFeelSequenceType feelType, int hitIndex, bool isFinalHit)
        {
            return feelType == CombatFeelSequenceType.Combo
                ? GetComboPreset(hitIndex, isFinalHit)
                : GetSpecialPreset(feelType);
        }

        public CombatFeelPreset GetComboPreset(int hitIndex, bool isFinalHit)
        {
            if (isFinalHit)
                return finisherPreset;

            if (comboHitPresets == null || comboHitPresets.Count == 0)
                return null;

            var index = Mathf.Clamp(hitIndex, 0, comboHitPresets.Count - 1);
            return comboHitPresets[index];
        }

        public CombatFeelPreset GetSpecialPreset(CombatFeelSequenceType type)
        {
            if (specialPresets != null)
            {
                foreach (var entry in specialPresets)
                {
                    if (entry != null && entry.type == type)
                        return entry.preset;
                }
            }

            GameLogger.LogWarning($"[CombatFeelPresetDatabaseSO] Thiếu entry cho type '{type}' trong '{name}'.");
            return null;
        }
    }
}