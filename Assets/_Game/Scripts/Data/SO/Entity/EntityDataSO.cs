using UnityEngine;
#if UNITY_EDITOR
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
#endif

namespace HeroTower.Entities
{
    public abstract class EntityDataSO : ScriptableObject
    {
        [Header("Base Info")]
        public string entityId;
        [Tooltip("Audio group id. Many entities can share one profile, e.g. goblin_lv1/2/3 -> goblin")]
        public string audioProfileId = "default_enemy";
        public string displayName;
        public GameObject prefab;
        public Sprite icon;
        public bool isBlocked = true;
        
        [Header("Interaction")]
        public float stopOffset = 0.4f;
        
        [Header("Display")]
        [Tooltip("Khoảng cách theo trục Y từ pivot entity đến vị trí hiển thị Power text.")]
        public float powerTextOffsetY = 7f;
        
        [Header("VFX Targeting")]
        public float divineSwordOffsetY = 9f;
    }
}
