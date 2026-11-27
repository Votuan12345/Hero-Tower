using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    // Núm độ khó (spec §8.2) + khoảng điểm mục tiêu (spec §10).
    [Serializable]
    public class GenKnobs
    {
        public float gate;
        public float margin;
        public float aboveEntryRatio;
        public float buff;
        public Vector2 trap;
        public Vector2 scoreBand;
    }

    [Serializable]
    public class GenThemeSet
    {
        public EnemyTheme theme;
        public EnemyDataSO tier1, tier2, tier3, weakenedBoss;
        public BossEntityDataSO boss;
        public RangeEnemyDataSO range;
        public BomberDataSO bomber;
        public RewardRoomDataSO ambush;
        public DoorDataSO door;
    }

    [CreateAssetMenu(fileName = "LevelGeneratorConfig", menuName = "HeroTower/Level Generator Config")]
    public class LevelGeneratorConfigSO : ScriptableObject
    {
        public const string DefaultPath = "Assets/_Game/Data/Configs/LevelGenerator/LevelGeneratorConfig.asset";

        [Title("Độ khó (index = GenDifficulty)")]
        public GenKnobs[] knobs =
        {
            new() { gate = 0.70f, margin = 1.15f, aboveEntryRatio = 0.50f, buff = 0.15f, trap = new Vector2(0.03f, 0.05f), scoreBand = new Vector2(20, 40) },
            new() { gate = 0.80f, margin = 1.08f, aboveEntryRatio = 0.65f, buff = 0.10f, trap = new Vector2(0.05f, 0.08f), scoreBand = new Vector2(40, 49) },
            new() { gate = 0.90f, margin = 1.03f, aboveEntryRatio = 0.80f, buff = 0.08f, trap = new Vector2(0.08f, 0.12f), scoreBand = new Vector2(49, 54) },
            new() { gate = 0.97f, margin = 1.01f, aboveEntryRatio = 0.90f, buff = 0.05f, trap = new Vector2(0.10f, 0.15f), scoreBand = new Vector2(54, 65) }
        };

        [Title("Entity")]
        public List<GenThemeSet> themes = new();
        public List<ItemDataSO> buffItems = new();
        public ItemDataSO bombTrap;
        // Theo cặp: TeleportGate_1, _1.2, _2, _2.2, _3, _3.2.
        public List<TeleportGateDataSO> teleportPairs = new();
        public LeverDataSO lever;
        public EndRoomDataSO endRoom;
        public PrincessDataSO princess;
        public List<RewardRoomDataSO> rewardRooms = new();
        public ItemUnlockDatabaseSO unlockDb;
        public BalanceConfigSO balanceConfig;
        public MapController referenceMap;

        [Title("Sinh")]
        public int simRuns = 200;
        public int maxNumberRounds = 4;
        public int maxTuneRounds = 3;
        public float cellStepX = 9f;
        public float cellStepY = 9f;
        // Xác suất bật ở Tự động: Teleport, Fog, Door, Range, Bomber, BombTrap, RewardRoom, BuffRv.
        public float[] autoChance = { 0.45f, 0.15f, 0.15f, 0.4f, 0.3f, 0.8f, 0.7f, 0.8f };

        public GenKnobs Knobs(GenDifficulty d) => knobs[(int)d];

        public GenThemeSet Theme(EnemyTheme t) => themes.FirstOrDefault(s => s.theme == t);

        public static LevelGeneratorConfigSO LoadDefault() => AssetDatabase.LoadAssetAtPath<LevelGeneratorConfigSO>(DefaultPath);

        // Tìm SO theo tên asset như GD đang dùng (spec §7.3).
        [Button]
        public void FillDefaults()
        {
            themes.Clear();
            foreach (EnemyTheme t in Enum.GetValues(typeof(EnemyTheme)))
            {
                themes.Add(new GenThemeSet
                {
                    theme = t,
                    tier1 = Find<EnemyDataSO>($"Enemy_{t}_1"),
                    tier2 = Find<EnemyDataSO>($"Enemy_{t}_2"),
                    tier3 = Find<EnemyDataSO>($"Enemy_{t}_3"),
                    weakenedBoss = Find<EnemyDataSO>($"Enemy_{t}_Weakened Boss"),
                    boss = Find<BossEntityDataSO>($"Boss_{t}"),
                    range = Find<RangeEnemyDataSO>($"RangeEnemy_{t}"),
                    bomber = Find<BomberDataSO>($"Enemy_{t}_Bomber"),
                    ambush = Find<RewardRoomDataSO>($"Trap_{t}_I_Ambush"),
                    // Không có Door_Theme2.
                    door = Find<DoorDataSO>(t == EnemyTheme.Skeleton ? "Door_Theme3" : "Door_Theme1")
                });
            }

            buffItems = new[] { "Sword", "Bow", "Armor" }
                .SelectMany(w => new[] { "I", "II", "III" }.Select(r => Find<ItemDataSO>($"{w}_{r}")))
                .Where(i => i != null).ToList();
            bombTrap = Find<ItemDataSO>("Boom");
            teleportPairs = new[] { "1", "1.2", "2", "2.2", "3", "3.2" }
                .Select(n => Find<TeleportGateDataSO>($"TeleportGate_{n}")).Where(g => g != null).ToList();
            lever = Find<LeverDataSO>("Lever");
            endRoom = Find<EndRoomDataSO>("EndRoom_Data_Key_200Coin");
            princess = Find<PrincessDataSO>("Princess");
            rewardRooms = new[] { "Reward_50Coin", "Reward_100Coin", "RewardRoom_200Coin" }
                .Select(Find<RewardRoomDataSO>).Where(r => r != null).ToList();
            unlockDb = Find<ItemUnlockDatabaseSO>("ItemUnlockDatabase");
            balanceConfig = Find<BalanceConfigSO>("BalanceConfig");
            var map = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Maps/MapNormal/Map_Level79.prefab");
            referenceMap = map != null ? map.GetComponent<MapController>() : null;
            EditorUtility.SetDirty(this);
        }

        private static T Find<T>(string assetName) where T : UnityEngine.Object
        {
            foreach (var guid in AssetDatabase.FindAssets($"t:{typeof(T).Name} {assetName}"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == assetName)
                    return asset;
            }

            return null;
        }
    }
}
