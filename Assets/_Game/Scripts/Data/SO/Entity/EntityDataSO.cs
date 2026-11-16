using UnityEngine;
using Sirenix.OdinInspector;

namespace HeroTower.Entities
{
    public abstract class EntityDataSO : ScriptableObject
    {
        [Header("Base Info")] 
        public string entityId;
        public string displayName;
        
        [ShowIf(nameof(IsEnemyData))]
        [Tooltip("Audio group id. Many entities can share one profile, e.g. goblin_lv1/2/3 -> goblin")]
        public string audioProfileId = "default_enemy";
        
        [HideIf(nameof(UsesAddressableRuntimePrefab))]
        [Tooltip(
            "Runtime prefab for non-addressable entities. For addressable entities, keep this empty in builds and use editorPrefab for previews.")]
        public GameObject prefab;
#if UNITY_EDITOR
        [ShowIf(nameof(UsesAddressableRuntimePrefab))]
        [Tooltip(
            "Editor-only preview prefab. Use this for addressable entities so the direct runtime prefab field can stay empty.")]
        public GameObject editorPrefab;

        public GameObject GetEditorPrefab() => editorPrefab != null ? editorPrefab : prefab;
#endif
        public Sprite icon;
        public bool isBlocked = true;

        [Header("Interaction")] public float stopOffset = 0.4f;
        public float interactionRadius = 0.4f;
        public float interactionCenterOffsetY = 0f;

        [Tooltip("Bán kính theo trục Y (quanh interactionCenterOffsetY) mà trong đó player được coi là đang bị entity này che khuất về mặt hình ảnh, dùng để quyết định sortingOrder ưu tiên player lên trên. Set to lớn hơn cho entity to (VD: Pharaoh Chest).")]
        public float sortingOverlapRangeY = 0.5f;

        [ShowIf(nameof(ShowPowerText))]
        [Header("Display")]
        [Tooltip("Khoảng cách theo trục Y từ pivot entity đến vị trí hiển thị Power text.")]
        public float powerTextOffsetY = 7f;

        [ShowIf(nameof(IsEnemyData))] 
        [Header("VFX Targeting")]
        public float divineSwordOffsetY = 9f;
        
        protected bool IsEnemyData => this is EnemyDataSO;

        protected bool UsesAddressableRuntimePrefab =>
            IsEnemyData
            || this is ItemDataSO itemData && itemData.HasAddressablePrefab
            || this is DecorDataSO decorData && decorData.HasAddressablePrefab
            || this is IAddressableEntityData addressableData && addressableData.HasAddressablePrefab;

        protected bool IsItemData => this is ItemDataSO;
        protected bool ShowPowerText => IsEnemyData || IsItemData;
        
#if UNITY_EDITOR
        [Button("Check Validate")]
        private void OnValidate()
        {
            if (!UsesAddressableRuntimePrefab)
                return;

            if (prefab == null)
                return;

            prefab = null;
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
            
            Debug.LogWarning($"{name}: Addressable entity prefab reference was cleared. Use editorPrefab for preview instead.",
                this);
        }
#endif
    }
}
