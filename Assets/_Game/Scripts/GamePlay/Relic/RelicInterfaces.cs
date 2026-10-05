using HeroTower.Entities;

namespace HeroTower.Relic
{
    // Modifier là hàm thuần (chỉ đọc state) — gọi được nhiều lần ở Preview.
    // Listener (IOn…) chỉ chạy ở Commit và là nơi duy nhất được đổi state relic.

    public interface IRelicInstantEffect
    {
        RelicPowerChange Apply(in RelicActionContext ctx);
    }

    public interface IKillRewardModifier
    {
        int ModifyKillReward(int value, in KillContext ctx);
    }

    public interface IItemValueModifier
    {
        PowerValue ModifyItemValue(PowerValue value, in ItemContext ctx);
    }

    public interface IOnEnemyKilled
    {
        void OnEnemyKilled(in KillContext ctx);
    }

    public interface IOnWeaponReceived
    {
        void OnWeaponReceived(in WeaponContext ctx);
    }

    public interface IOnPhaseEntered
    {
        void OnPhaseEntered(int phaseIndex);
    }

    public interface IRelicModifierView
    {
        int PreviewKillReward(EnemyEntity enemy, int baseReward, KillSource source);
        PowerValue PreviewItemValue(ItemEntity item, PowerValue baseValue);
    }
}
