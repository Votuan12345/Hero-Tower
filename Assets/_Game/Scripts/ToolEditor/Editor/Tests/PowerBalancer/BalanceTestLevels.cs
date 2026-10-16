using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;

namespace HeroTower.Tests.PowerBalancer
{
    // Dựng level thuần cho test (không cần asset).
    public static class BalanceTestLevels
    {
        public static BalancePhase Phase(int index = 0, LevelType type = LevelType.Normal, string start = "s")
        {
            var phase = new BalancePhase { Index = index, LevelType = type, StartNodeId = start };
            phase.Nodes[start] = new BalanceNode { Id = start, Phase = index, IsStart = true };
            return phase;
        }

        public static BalanceNode Add(BalancePhase phase, string id, params BalanceEntity[] entities)
        {
            var node = new BalanceNode { Id = id, Phase = phase.Index };
            node.Entities.AddRange(entities);
            phase.Nodes[id] = node;
            return node;
        }

        public static void Link(BalancePhase phase, string a, string b)
        {
            if (!phase.Nodes[a].Neighbors.Contains(b)) phase.Nodes[a].Neighbors.Add(b);
            if (!phase.Nodes[b].Neighbors.Contains(a)) phase.Nodes[b].Neighbors.Add(a);
        }

        // Nối chuỗi a-b-c-...
        public static void Chain(BalancePhase phase, params string[] ids)
        {
            for (int i = 0; i + 1 < ids.Length; i++)
                Link(phase, ids[i], ids[i + 1]);
        }

        public static BalanceEntity Enemy(int power) => new() { Kind = BalanceEntityKind.Enemy, Current = power, Value = power };
        public static BalanceEntity Boss(int power) => new() { Kind = BalanceEntityKind.Boss, Current = power, Value = power };
        public static BalanceEntity Buff(int value) => new() { Kind = BalanceEntityKind.Item, ItemType = ItemType.Buff, Current = value, Value = value };
        public static BalanceEntity Debuff(int value) => new() { Kind = BalanceEntityKind.Item, ItemType = ItemType.DeBuff, Current = value, Value = value };
        public static BalanceEntity Multiplier(int factor) => new() { Kind = BalanceEntityKind.Item, ItemType = ItemType.Multiplier, Current = factor, Value = factor };
        public static BalanceEntity Of(BalanceEntityKind kind) => new() { Kind = kind };
        public static BalanceEntity Lever(int id) => new() { Kind = BalanceEntityKind.Lever, LeverTriggerId = id };
        public static BalanceEntity Gate(int pairId) => new() { Kind = BalanceEntityKind.Teleport, TeleportPairId = pairId };

        public static BalanceEntity Door(params int[] required)
        {
            var door = new BalanceEntity { Kind = BalanceEntityKind.Door };
            door.RequiredTriggerIds.AddRange(required);
            return door;
        }

        public static BalanceLevel MakeLevel(int startPower, params BalancePhase[] phases)
        {
            var level = new BalanceLevel { StartPower = startPower };
            level.Phases.AddRange(phases);
            return level;
        }
    }
}
