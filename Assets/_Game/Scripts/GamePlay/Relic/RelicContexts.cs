using HeroTower.Entities;
using HeroTower.Shared;

namespace HeroTower.Relic
{
    public enum KillSource
    {
        Combat,
        DivineSword,
        Ambush,
        LastResort
    }

    public enum WeaponSource
    {
        Map,
        RewardRoom,
        EndRoom
    }

    public readonly struct KillContext
    {
        public readonly EnemyEntity Enemy;
        public readonly int BaseReward;
        public readonly EnemyEnergyTier Tier;
        public readonly int PhaseIndex;
        public readonly KillSource Source;

        public KillContext(EnemyEntity enemy, int baseReward, EnemyEnergyTier tier, int phaseIndex, KillSource source)
        {
            Enemy = enemy;
            BaseReward = baseReward;
            Tier = tier;
            PhaseIndex = phaseIndex;
            Source = source;
        }

        // Spec D25: kill không điểm (Ambush) chỉ cộng Energy, không chạy modifier/listener.
        public bool IsRewarded => BaseReward > 0;
    }

    public readonly struct ItemContext
    {
        public readonly ItemEntity Item;
        public readonly bool IsWeapon;
        public readonly bool IsNegative;
        public readonly int PhaseIndex;

        public ItemContext(ItemEntity item, bool isWeapon, bool isNegative, int phaseIndex)
        {
            Item = item;
            IsWeapon = isWeapon;
            IsNegative = isNegative;
            PhaseIndex = phaseIndex;
        }
    }

    public readonly struct WeaponContext
    {
        public readonly ItemDataSO WeaponItem;
        public readonly WeaponSource Source;

        public WeaponContext(ItemDataSO weaponItem, WeaponSource source)
        {
            WeaponItem = weaponItem;
            Source = source;
        }
    }

    public readonly struct NodeContext
    {
        public readonly string NodeId;
        public readonly int PhaseIndex;

        public NodeContext(string nodeId, int phaseIndex)
        {
            NodeId = nodeId;
            PhaseIndex = phaseIndex;
        }

        // Map phase 2/3 có thể dùng lại nodeId của phase 1 → khoá theo phase.
        public string Key => $"{PhaseIndex}:{NodeId}";
    }

    public readonly struct RewardRoomContext
    {
        public readonly ItemDataSO Item;
        public readonly bool IsWeapon;
        public readonly int PhaseIndex;

        public RewardRoomContext(ItemDataSO item, bool isWeapon, int phaseIndex)
        {
            Item = item;
            IsWeapon = isWeapon;
            PhaseIndex = phaseIndex;
        }
    }

    public readonly struct ItemAppliedContext
    {
        public readonly ItemDataSO ItemData;
        public readonly int AppliedDelta;
        public readonly bool IsNegative;

        public ItemAppliedContext(ItemDataSO itemData, int appliedDelta, bool isNegative)
        {
            ItemData = itemData;
            AppliedDelta = appliedDelta;
            IsNegative = isNegative;
        }
    }

    public readonly struct ChargedOutcome
    {
        public readonly int PlayerCost;
        public readonly int NewTargetPower;
        public readonly bool KillsTarget;

        public ChargedOutcome(int playerCost, int newTargetPower, bool killsTarget)
        {
            PlayerCost = playerCost;
            NewTargetPower = newTargetPower;
            KillsTarget = killsTarget;
        }
    }

    public readonly struct RelicActionContext
    {
        public readonly int CurrentPower;

        public RelicActionContext(int currentPower)
        {
            CurrentPower = currentPower;
        }
    }

    public readonly struct RelicPowerChange
    {
        public readonly int Delta;

        public RelicPowerChange(int delta)
        {
            Delta = delta;
        }

        public static RelicPowerChange None => default;
    }
}
