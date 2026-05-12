using UnityEngine;

namespace HeroTower.Entities
{
    /// <summary>
    /// Base ScriptableObject cho tất cả entity trong game.
    /// EnemyDataSO, ItemDataSO, PrincessDataSO đều kế thừa từ đây.
    /// </summary>
    public abstract class EntityDataSO : ScriptableObject
    {
        [Header("Base Info")]
        public string entityId;
        public string displayName;
        public GameObject prefab;
        public Sprite icon;
    }
}
