using HeroTower.Entities;
using HeroTower.Shared;

namespace HeroTower.Relic
{
    public enum KillSource
    {
        Combat,
        DivineSword,
        Ambush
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
