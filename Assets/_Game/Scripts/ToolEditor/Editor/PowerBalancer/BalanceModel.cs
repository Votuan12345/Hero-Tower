using System;
using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Level;
using HeroTower.Relic;
using HeroTower.Shared;

namespace HeroTower.Editor.PowerBalancer
{
    public enum BalanceEntityKind
    {
        Enemy,
        Boss,
        Item,
        Key,
        RewardRoom,
        Ambush,
        Princess,
        EndRoom,
        Lever,
        Door,
        PhaseDoor,
        Teleport,
        Ignored
    }

    public enum BalanceDifficulty { Easy, Normal, Hard }

    public enum BalancePolicy { Sensible, Random, Greedy, LowestRisk, NearestGoal }

    public enum BalanceBombScenario { TakeHitAfterCombat, Evade }

    public enum BalanceRelicPick { Random, BestImmediate }

    public sealed class BalanceEntity
    {
        // Index trong NodeSpawnConfig.entities — đích ghi khi Apply.
        public int SpawnIndex;
        public BalanceEntityKind Kind;
        public EntityDataSO Data;
        public int Current;
        public int Value;
        public bool Locked;
        public bool IsRv;
        public bool RvAllowOp;
        public ItemType ItemType;
        public bool IsWeapon;
        public bool IsSword;
        public bool IsBow;
        // Item có prefab TrapEntity (SO itemType DeBuff): cầm Bow thì bị bắn từ xa, không trừ Power.
        public bool IsTrap;
        public bool IsBombTrap;
        public EnemyEnergyTier Tier = EnemyEnergyTier.I;
        public int RangedDamage = -1;
        public int RangedRadius;
        public float BombRadius;
        public int LeverTriggerId = -1;
        public int TeleportPairId = -1;
        public List<int> RequiredTriggerIds = new();
        public List<RewardRoomRewardEntry> Rewards = new();
        public int AmbushPower;

        public bool IsEnemy => Kind is BalanceEntityKind.Enemy or BalanceEntityKind.Boss;

        public bool IsNumeric => IsEnemy || Kind == BalanceEntityKind.Item;

        public BalanceEntity Clone()
        {
            var copy = (BalanceEntity)MemberwiseClone();
            copy.RequiredTriggerIds = new List<int>(RequiredTriggerIds);
            copy.Rewards = new List<RewardRoomRewardEntry>(Rewards);
            return copy;
        }
    }

    public sealed class BalanceNode
    {
        public string Id;
        public int Phase;
        // Index trong LevelConfigSO.spawnConfigs, -1 = node trống.
        public int SpawnConfigIndex = -1;
        public bool IsStart;
        public List<string> Neighbors = new();
        public List<BalanceEntity> Entities = new();
        // Rỗng = không bị Fog; nhiều Fog che cùng node → gộp trigger (AND).
        public List<int> FogTriggerIds = new();
        // Fog không có Required Trigger Id: runtime không bao giờ mở (LeverTriggerGroup rỗng) → luôn che.
        public bool FogPermanent;

        public string Key => Phase + ":" + Id;

        public int TotalEnemyPower
        {
            get
            {
                int total = 0;
                foreach (var entity in Entities)
                {
                    if (entity.IsEnemy)
                        total = checked(total + entity.Value);
                }

                return total;
            }
        }

        public bool HasCombat => Entities.Exists(e => e.IsEnemy);

        public bool Has(BalanceEntityKind kind) => Entities.Exists(e => e.Kind == kind);

        // Runtime: Princess / EndRoom kết thúc level ở mọi LevelType; Boss chỉ thắng ở level Boss.
        // Chỉ xét phần node thật sự được xử lý khi tới (Resolved).
        public bool IsGoal(LevelType levelType)
        {
            foreach (var entity in Resolved())
            {
                if (entity.Kind is BalanceEntityKind.Princess or BalanceEntityKind.EndRoom)
                    return true;
                if (levelType == LevelType.Boss && entity.Kind == BalanceEntityKind.Boss)
                    return true;
            }

            return false;
        }

        // InteractionResolver: combat → (Teleport: đường đi, xem BalancePhaseState) → Lever → Item → Reward Room → Princess → EndRoom.
        // Mỗi lần tới chỉ xử lý 1 loại; sau combat chỉ nối Princess (PlayerAttackState). Node đã tới không chọn lại được.
        public List<BalanceEntity> Resolved()
        {
            if (HasCombat)
                return Entities.FindAll(e => e.IsEnemy || e.Kind == BalanceEntityKind.Princess);

            var lever = Entities.Find(e => e.Kind == BalanceEntityKind.Lever);
            if (lever != null)
                return new List<BalanceEntity> { lever };

            var items = Entities.FindAll(e => e.Kind is BalanceEntityKind.Item or BalanceEntityKind.Key);
            if (items.Count > 0)
                return items;

            foreach (var kind in new[] { BalanceEntityKind.RewardRoom, BalanceEntityKind.Ambush, BalanceEntityKind.Princess, BalanceEntityKind.EndRoom, BalanceEntityKind.PhaseDoor })
            {
                var entity = Entities.Find(e => e.Kind == kind);
                if (entity != null)
                    return new List<BalanceEntity> { entity };
            }

            return new List<BalanceEntity>();
        }

        public BalanceNode Clone()
        {
            var copy = (BalanceNode)MemberwiseClone();
            copy.Neighbors = new List<string>(Neighbors);
            copy.FogTriggerIds = new List<int>(FogTriggerIds);
            copy.Entities = Entities.ConvertAll(e => e.Clone());
            return copy;
        }
    }

    public sealed class BalancePhase
    {
        public int Index;
        public LevelConfigSO Config;
        public LevelType LevelType;
        public string StartNodeId;
        // Độ khó riêng của phase (lấy tỉ lệ đề xuất); null = dùng độ khó chung của level.
        public BalanceDifficulty? Difficulty;
        public Dictionary<string, BalanceNode> Nodes = new();

        public BalancePhase Clone()
        {
            var copy = (BalancePhase)MemberwiseClone();
            copy.Nodes = new Dictionary<string, BalanceNode>();
            foreach (var pair in Nodes)
                copy.Nodes[pair.Key] = pair.Value.Clone();
            return copy;
        }
    }

    public sealed class BalanceLevel
    {
        public LevelConfigSO Root;
        public RelicDatabaseSO Database;
        public int StartPower;
        public List<BalancePhase> Phases = new();
        public List<RelicDataSO> Pool = new();

        public bool IsMultiPhase => Phases.Count >= 2;

        public IEnumerable<BalanceNode> AllNodes
        {
            get
            {
                foreach (var phase in Phases)
                {
                    foreach (var node in phase.Nodes.Values)
                        yield return node;
                }
            }
        }

        public BalanceNode FindNode(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            int split = key.IndexOf(':');
            if (split <= 0 || !int.TryParse(key.Substring(0, split), out int phase)) return null;
            if (phase < 0 || phase >= Phases.Count) return null;

            Phases[phase].Nodes.TryGetValue(key.Substring(split + 1), out var node);
            return node;
        }

        public BalanceLevel Clone()
        {
            var copy = (BalanceLevel)MemberwiseClone();
            copy.Phases = Phases.ConvertAll(p => p.Clone());
            copy.Pool = new List<RelicDataSO>(Pool);
            return copy;
        }
    }

    public sealed class BalanceIssues
    {
        public List<string> Errors = new();
        public List<string> Warnings = new();
        // Giới hạn mô phỏng — luôn hiện trong báo cáo (spec anti-goal: không âm thầm coi là đã tính đúng).
        public List<string> Limits = new();

        public bool HasErrors => Errors.Count > 0;

        public void Limit(string message)
        {
            if (!Warnings.Contains(message)) Warnings.Add(message);
            if (!Limits.Contains(message)) Limits.Add(message);
        }
    }

    [Serializable]
    public sealed class BalanceSettings
    {
        public BalanceDifficulty difficulty = BalanceDifficulty.Normal;
        public int runs = 1000;
        public int seed = 31;
        public BalancePolicy policy = BalancePolicy.Sensible;
        public bool traverseCleared = true;
        public bool includeRelics = true;
        public int relicCap = 5;
        public BalanceRelicPick relicPick = BalanceRelicPick.Random;
        public bool claimRv;
        public BalanceBombScenario bomb = BalanceBombScenario.TakeHitAfterCombat;
    }
}
