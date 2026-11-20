using System;
using System.Collections.Generic;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Enemy_", menuName = "HeroTower/Entities/Enemy")]
    public class EnemyDataSO : EntityDataSO
    {
        [Header("Combat")]
        [Min(1)]
        public int power = 1;

        [Min(0f)]
        [Tooltip("Hệ số lực hất khi chết (finisher deathLaunch). 0 = không bị hất (VD Bomber, Boss).")]
        public float deathLaunchMultiplier = 1f;

        [Header("Relic")]
        [Tooltip("Tier Energy khi bị tiêu diệt (I..IV = 1..4 Energy). Điền theo sheet Character của GD.")]
        public EnemyEnergyTier energyTier = EnemyEnergyTier.I;

        [Header("Addressables")]
        [Tooltip("Runtime prefab loaded through Addressables for enemy/boss entities.")]
        public AssetReferenceGameObject addressablePrefab;
        
        [Tooltip("Cac moc enemy gay hurt cho player trong mot animation attack.")]
        public List<AttackHitEvent> attackHitEvents = new();

        [Tooltip("VFX attack sinh vao EnemyEntity vfxSlot, bat theo delay khi enemy attack.")]
        public List<EnemyAttackVFXConfig> attackVFXs = new();

        [Header("Attack Style")]
        [HideIf(nameof(AlwaysRanged))]
        [Tooltip("Ranged = khi thua quái bắn đạn/VFX thay vì chém. Luật chơi không đổi. Prefab cần component EnemyRangedAttack.")]
        public EnemyAttackStyle attackStyle = EnemyAttackStyle.Melee;

        [ShowIf(nameof(IsRangedAttacker))]
        public EnemyRangedAttackConfig rangedAttack = new();

        protected virtual bool AlwaysRanged => false;
        public bool IsRangedAttacker => AlwaysRanged || attackStyle == EnemyAttackStyle.Ranged;

        [Header("Power Orb VFX")]
        [Min(0)]
        [Tooltip("So hat sang bay ve player sau khi enemy bi tieu diet.")]
        public int powerOrbCount = 2;

#if UNITY_EDITOR
        private static string _attackHitEventsClipboardJson;
        private static string _attackVFXsClipboardJson;

        [Button("Copy Hit Events"), BoxGroup("Clipboard")]
        protected void CopyAttackHitEvents()
        {
            var wrapper = new AttackHitEventListClipboard
            {
                items = attackHitEvents ?? new List<AttackHitEvent>()
            };

            _attackHitEventsClipboardJson = EditorJsonUtility.ToJson(wrapper);
        }

        [Button("Paste Hit Events"), BoxGroup("Clipboard")]
        protected void PasteAttackHitEvents()
        {
            if (string.IsNullOrEmpty(_attackHitEventsClipboardJson))
            {
                Debug.LogWarning("[EnemyDataSO] No copied attack hit events to paste.");
                return;
            }

            var wrapper = new AttackHitEventListClipboard();
            EditorJsonUtility.FromJsonOverwrite(_attackHitEventsClipboardJson, wrapper);

            Undo.RecordObject(this, "Paste Attack Hit Events");
            attackHitEvents = wrapper.items ?? new List<AttackHitEvent>();
            EditorUtility.SetDirty(this);
        }

        [Button("Copy Attack VFXs"), BoxGroup("Clipboard")]
        protected void CopyAttackVFXs()
        {
            var wrapper = new EnemyAttackVFXListClipboard
            {
                items = attackVFXs ?? new List<EnemyAttackVFXConfig>()
            };

            _attackVFXsClipboardJson = EditorJsonUtility.ToJson(wrapper);
        }

        [Button("Paste Attack VFXs"), BoxGroup("Clipboard")]
        protected void PasteAttackVFXs()
        {
            if (string.IsNullOrEmpty(_attackVFXsClipboardJson))
            {
                Debug.LogWarning("[EnemyDataSO] No copied attack VFXs to paste.");
                return;
            }

            var wrapper = new EnemyAttackVFXListClipboard();
            EditorJsonUtility.FromJsonOverwrite(_attackVFXsClipboardJson, wrapper);

            Undo.RecordObject(this, "Paste Attack VFXs");
            attackVFXs = wrapper.items ?? new List<EnemyAttackVFXConfig>();
            EditorUtility.SetDirty(this);
        }

        [Serializable]
        private class AttackHitEventListClipboard
        {
            public List<AttackHitEvent> items = new();
        }

        [Serializable]
        private class EnemyAttackVFXListClipboard
        {
            public List<EnemyAttackVFXConfig> items = new();
        }
#endif
    }

    [System.Serializable]
    public class EnemyAttackVFXConfig
    {
        [Tooltip("Dung cho EnemyDataSO: prefab se duoc sinh vao vfxSlot mot lan.")]
        public GameObject vfxPrefab;

        [Tooltip("Local position cua VFX khi sinh vao vfxSlot.")]
        public Vector3 offset;
        public float delay;
        public Vector3 rotation;
        public Vector3 localScale = Vector3.one;

        [Tooltip("Gan VFX vao bowVfxAnchor cua EnemyEntity (BoneFollower bam bone Spine) thay vi vfxSlot - VFX bam theo tay/cung khi IK aim. " +
                 "offset tinh theo anchor. Anchor chua gan = dung vfxSlot.")]
        public bool attachToBowAnchor;

        [Min(0f)]
        [Tooltip("0 = khong tu tat (giu nguyen hanh vi cu). > 0 = tu SetActive(false) sau tung nay giay ke tu luc VFX duoc bat - dung cho VFX loop khong tu tat (VD: glow dau truong khi cast).")]
        public float autoStopDelay = 0f;
    }
}
