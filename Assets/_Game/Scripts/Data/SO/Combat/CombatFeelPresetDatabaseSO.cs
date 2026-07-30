using System.Collections.Generic;
using HeroTower.Camera;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Core
{
    public enum CombatFeelSequenceType
    {
        Combo,
        DivineSword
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