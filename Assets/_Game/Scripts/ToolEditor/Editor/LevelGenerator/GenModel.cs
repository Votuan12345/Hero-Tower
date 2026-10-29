using System.Collections.Generic;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    public enum GenDifficulty { Easy, Normal, Hard, VeryHard }

    public enum GenShape { Straight, Medium, Branchy }

    public enum GenGoal { Auto, Boss, EndRoom, Princess }

    public enum GenRole { None, Bait, Gate, Deep, Blocker, Wall }

    public enum GenEntityKind { None, Enemy, Range, Bomber, Boss, Buff, BuffRv, BombTrap, RewardRoom, Ambush, Teleport, Lever, Door, EndRoom, Princess }

    // Trường nhập (spec §4). Số cơ chế: -1 = Tự động, 0 = Tắt, >0 = đúng số đó.
    public sealed class GenRequest
    {
        public int LevelNumber;
        public GenGoal Goal = GenGoal.Auto;
        public int NodeCount = 18;
        public GenShape Shape = GenShape.Medium;
        public GenDifficulty Difficulty = GenDifficulty.Normal;
        public int StartPower = 100;
        public EnemyTheme? Theme;
        public int Teleports = -1;
        public int Fogs = -1;
        public int Doors = -1;
        public int Ranges = -1;
        public int Bombers = -1;
        public int BombTraps = -1;
        public int RewardRooms = -1;
        public int BuffRvs = -1;
        public int Seed;
        public int Variants = 4;

        public GenRequest Clone() => (GenRequest)MemberwiseClone();
    }

    public sealed class GenNode
    {
        public string Id;
        public Vector2Int Cell;
        public List<string> Neighbors = new();
        public GenEntityKind Kind;
        public GenRole Role;
        public int Value;
        // Range: sát thương bắn (rangeAttackDamageOverride), -1 = mặc định SO.
        public int Damage = -1;
        // Hệ số ngẫu nhiên 0..1 bốc một lần (GenNumbers.Initial) để Refine hội tụ.
        public float Jitter;
        public int TeleportPairId = -1;
        public int LeverTriggerId = -1;
        public List<int> RequiredTriggerIds = new();

        public bool IsCombat => Kind is GenEntityKind.Enemy or GenEntityKind.Range or GenEntityKind.Bomber or GenEntityKind.Boss;
    }

    public sealed class GenFog
    {
        public List<string> NodeIds = new();
        public int TriggerId;
    }

    public sealed class GenMap
    {
        public Dictionary<string, GenNode> Nodes = new();
        public string StartId = "Node_1";
        public string GoalId;
        public List<GenFog> Fogs = new();
        public LevelType LevelType;
        public EnemyTheme Theme;
        public List<string> Failures = new();

        public bool Failed => Failures.Count > 0;
    }
}
