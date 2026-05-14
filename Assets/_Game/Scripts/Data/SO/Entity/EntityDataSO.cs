using UnityEngine;

namespace HeroTower.Entities
{
    public abstract class EntityDataSO : ScriptableObject
    {
        [Header("Base Info")]
        public string entityId;
        public string displayName;
        public GameObject prefab;
        public Sprite icon;
        public bool isBlocked = true;
        
        [Header("Interaction")]
        public float stopOffset = 0.4f;
    }
}
