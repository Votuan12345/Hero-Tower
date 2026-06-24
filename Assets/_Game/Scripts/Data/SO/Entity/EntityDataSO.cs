using UnityEngine;
using Sirenix.OdinInspector;

namespace HeroTower.Entities
{
    public abstract class EntityDataSO : ScriptableObject
    {
        [Header("Base Info")] public string entityId;

        [Tooltip("Audio group id. Many entities can share one profile, e.g. goblin_lv1/2/3 -> goblin")]
        public string audioProfileId = "default_enemy";

        public string displayName;
        [HideIf("IsEnemyData")]
        [Tooltip("Runtime prefab for non-addressable entities. For addressable enemy/boss, keep this empty in builds and use editorPrefab for previews.")]
        public GameObject prefab;
#if UNITY_EDITOR
        [ShowIf("IsEnemyData")]
        [Tooltip("Editor-only preview prefab. Use this for addressable enemy/boss so the direct runtime prefab field can stay empty.")]
        public GameObject editorPrefab;
        public GameObject GetEditorPrefab() => editorPrefab != null ? editorPrefab : prefab;
#endif
        public Sprite icon;
        public bool isBlocked = true;

        [Header("Interaction")] public float stopOffset = 0.4f;

        [Header("Display")] 
        [Tooltip("Khoảng cách theo trục Y từ pivot entity đến vị trí hiển thị Power text.")]
        public float powerTextOffsetY = 7f;

        [Header("VFX Targeting")] public float divineSwordOffsetY = 9f;

        private bool IsEnemyData => this is EnemyDataSO;

#if UNITY_EDITOR
        [Button("Check Validate")]
        private void OnValidate()
        {
            if (!IsEnemyData)
                return;

            if (prefab == null)
                return;

            prefab = null;
            UnityEditor.EditorUtility.SetDirty(this);

            Debug.LogWarning($"{name}: Enemy/Boss prefab reference was cleared. Use editorPrefab for preview instead.",
                this);
        }
#endif
    }
}