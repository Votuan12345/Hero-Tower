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

    public interface IRewardRoomPowerModifier
    {
        PowerValue ModifyRewardRoomPower(PowerValue value, in RewardRoomContext ctx);
    }

    // Số đếm live thay {N} trong mô tả (Current Relics panel).
    public interface IRelicDescriptionCounter
    {
        int DescriptionCounter { get; }
    }

    // Đổi Power enemy khi nhận relic (Power Sacrifice) — thuần, caller áp vào entity.
    public interface IRelicEnemyPowerEffect
    {
        int ModifyEnemyPower(int power);
    }

    // delta âm = damage.
    public interface IBombValueModifier
    {
        int ModifyBombDelta(int delta);
    }

    // Charged relic (Power Sacrifice, Last Resort): Resolve thuần, ConsumeCharge đổi state.
    public interface IRelicChargedAction
    {
        int Charges { get; }
        ChargedOutcome Resolve(int playerPower, int targetPower);
        void ConsumeCharge();
    }

    public interface IRelicCountdown
    {
        bool IsCountdownActive { get; }
        int CountdownRemaining { get; }
    }

    public interface IOnItemApplied
    {
        void OnItemApplied(in ItemAppliedContext ctx);
    }

    public interface IOnNodePowerEffect
    {
        void OnNodePowerEffect(in NodeContext ctx);
    }

    public interface IOnNodeInteracted
    {
        void OnNodeInteracted(in NodeContext ctx);
    }

    public interface IOnIdleSettled
    {
        RelicPowerChange OnIdleSettled(in RelicActionContext ctx);
    }

    public interface IOnRevived
    {
        void OnRevived();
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
        int PreviewBombDelta(int delta);
    }
}
