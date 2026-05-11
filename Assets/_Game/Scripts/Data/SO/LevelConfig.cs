using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Core
{
    /// <summary>
    /// ScriptableObject chứa config của 1 level.
    /// Tạo trong Unity: Right Click → Create → HeroTower → LevelConfig
    /// </summary>
    [CreateAssetMenu(fileName = "Level_001", menuName = "HeroTower/LevelConfig")]
    public class LevelConfig : ScriptableObject
    {
        [Header("Level Info")]
        public int     LevelIndex;
        public LevelType LevelType = LevelType.Normal;

        [Header("Player")]
        [Tooltip("P₀ — điểm bắt đầu của player")]
        public float StartPower = 10f;

        [Header("Enemies")]
        public int   NormalBotCount = 3;
        public float EnemyPowerMin  = 1f;
        public float EnemyPowerMax  = 5f;

        [Header("Boss (LevelType = Boss)")]
        public bool  HasBoss       = false;
        public float BossPower     = 84f;

        [Header("Items — Buff")]
        public int   BuffItemCount  = 2;
        public float ItemValueMin   = 2f;
        public float ItemValueMax   = 4f;

        [Header("Items — DeBuff")]
        public int   DeBufItemCount = 0;
        public float DeBufValueMin  = 0f;
        public float DeBufValueMax  = 0f;

        [Header("Keys (LevelType = Boss)")]
        public bool HasKeys = false;

        [Header("Rewards")]
        public int BaseCoins = 50;

        [Header("Unlocked Item Types")]
        [Tooltip("Danh sách ItemType được phép spawn ở level này (theo GDD Level Unlock)")]
        public List<ItemType> AllowedItemTypes = new();

        [Header("Map")]
        [Tooltip("Prefab của map/level này. Null nếu dùng chung 1 map scene.")]
        public GameObject MapPrefab;

#if UNITY_EDITOR
        [Button("Auto-fill Allowed Items by Level")]
        void AutoFillAllowedItems()
        {
            AllowedItemTypes.Clear();
            
            if (LevelIndex >= 2)  AllowedItemTypes.Add(ItemType.SwordTier1);
            if (LevelIndex >= 4)  AllowedItemTypes.Add(ItemType.BowTier1);
            if (LevelIndex >= 5)  { AllowedItemTypes.Add(ItemType.TrapBear); AllowedItemTypes.Add(ItemType.Key); }
            if (LevelIndex >= 6)  AllowedItemTypes.Add(ItemType.ArmorTier1);
            if (LevelIndex >= 7)  AllowedItemTypes.Add(ItemType.TrapPoison);
            if (LevelIndex >= 10) AllowedItemTypes.Add(ItemType.TrapSpike);
            if (LevelIndex >= 11) { AllowedItemTypes.Add(ItemType.SwordTier2); AllowedItemTypes.Add(ItemType.DivineSword); }
            if (LevelIndex >= 13) AllowedItemTypes.Add(ItemType.GodBlessing);
            if (LevelIndex >= 15) { AllowedItemTypes.Add(ItemType.GodGuides); AllowedItemTypes.Add(ItemType.Boom); }
            if (LevelIndex >= 16) AllowedItemTypes.Add(ItemType.BowTier2);
            if (LevelIndex >= 21) AllowedItemTypes.Add(ItemType.ArmorTier2);
            if (LevelIndex >= 26) AllowedItemTypes.Add(ItemType.SwordTier3);
            if (LevelIndex >= 31) AllowedItemTypes.Add(ItemType.BowTier3);
            if (LevelIndex >= 36) AllowedItemTypes.Add(ItemType.ArmorTier3);

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[LevelConfig] Auto-filled {AllowedItemTypes.Count} item types for Level {LevelIndex}.");
        }

        [Button("Apply Formula Suggestions")]
        void ApplyFormulaValues()
        {
            StartPower    = 10f + (LevelIndex - 1) * 2f;
            EnemyPowerMin = LevelIndex * 1.5f * 0.6f;
            EnemyPowerMax = LevelIndex * 1.5f;
            ItemValueMin  = LevelIndex * 1.2f * 0.6f;
            ItemValueMax  = LevelIndex * 1.2f;
            if (HasBoss)
                BossPower = StartPower * 3f;
            if (DeBufItemCount > 0)
            {
                DeBufValueMin = LevelIndex * 0.8f * 0.5f;
                DeBufValueMax = LevelIndex * 0.8f;
            }
            BaseCoins = 50 + LevelIndex * 10;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[LevelConfig] Formula values applied for Level {LevelIndex}.");
        }
#endif
    }
}
