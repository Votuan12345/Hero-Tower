using System;
using System.Collections.Generic;

namespace HeroTower.Relic
{
    public enum EnergyGainResult
    {
        None,
        PopupPending,
        MaxRelicTooltip
    }

    public class RelicRunState
    {

        private readonly List<RelicRuntime> _owned = new();
        private readonly List<IKillRewardModifier> _killModifiers = new();
        private readonly List<IItemValueModifier> _itemModifiers = new();
        private readonly List<IOnEnemyKilled> _killListeners = new();
        private readonly List<IOnWeaponReceived> _weaponListeners = new();
        private readonly List<IOnPhaseEntered> _phaseListeners = new();
        private readonly List<IRewardRoomPowerModifier> _rewardRoomModifiers = new();
        private readonly List<IBombValueModifier> _bombModifiers = new();
        private readonly List<IOnItemApplied> _itemAppliedListeners = new();
        private readonly List<IOnNodePowerEffect> _nodePowerListeners = new();
        private readonly List<IOnNodeInteracted> _nodeInteractedListeners = new();
        private readonly List<IOnIdleSettled> _idleSettledListeners = new();
        private readonly List<IOnRevived> _revivedListeners = new();
        private readonly List<IRelicChargedAction> _charged = new();
        private readonly List<IRelicCountdown> _countdowns = new();

        public RelicRunState(int maxEnergy, int maxRelics, RerollBudget reroll = null)
        {
            MaxEnergy = maxEnergy;
            MaxRelics = maxRelics;
            Reroll = reroll;
        }

        public RerollBudget Reroll { get; }
        public int MaxEnergy { get; }
        public int MaxRelics { get; }
        public IReadOnlyList<RelicRuntime> Owned => _owned;
        public int OwnedCount => _owned.Count;
        public int Energy { get; private set; }
        public bool HasPendingPopup { get; private set; }

        public bool IsOwned(string relicId)
        {
            if (string.IsNullOrEmpty(relicId))
                return false;

            for (int i = 0; i < _owned.Count; i++)
            {
                if (_owned[i].Id == relicId)
                    return true;
            }

            return false;
        }

        public bool TryAdd(RelicRuntime relic)
        {
            if (relic == null) return false;
            if (_owned.Count >= MaxRelics) return false;
            if (!string.IsNullOrEmpty(relic.Id) && IsOwned(relic.Id)) return false;

            _owned.Add(relic);

            if (relic is IKillRewardModifier killModifier) _killModifiers.Add(killModifier);
            if (relic is IItemValueModifier itemModifier) _itemModifiers.Add(itemModifier);
            if (relic is IOnEnemyKilled killListener) _killListeners.Add(killListener);
            if (relic is IOnWeaponReceived weaponListener) _weaponListeners.Add(weaponListener);
            if (relic is IOnPhaseEntered phaseListener) _phaseListeners.Add(phaseListener);
            if (relic is IRewardRoomPowerModifier roomModifier) _rewardRoomModifiers.Add(roomModifier);
            if (relic is IBombValueModifier bombModifier) _bombModifiers.Add(bombModifier);
            if (relic is IOnItemApplied itemApplied) _itemAppliedListeners.Add(itemApplied);
            if (relic is IOnNodePowerEffect nodePower) _nodePowerListeners.Add(nodePower);
            if (relic is IOnNodeInteracted nodeInteracted) _nodeInteractedListeners.Add(nodeInteracted);
            if (relic is IOnIdleSettled idleSettled) _idleSettledListeners.Add(idleSettled);
            if (relic is IOnRevived revived) _revivedListeners.Add(revived);
            if (relic is IRelicChargedAction charged) _charged.Add(charged);
            if (relic is IRelicCountdown countdown) _countdowns.Add(countdown);

            return true;
        }

        public void Reset()
        {
            _owned.Clear();
            _killModifiers.Clear();
            _itemModifiers.Clear();
            _killListeners.Clear();
            _weaponListeners.Clear();
            _phaseListeners.Clear();
            _rewardRoomModifiers.Clear();
            _bombModifiers.Clear();
            _itemAppliedListeners.Clear();
            _nodePowerListeners.Clear();
            _nodeInteractedListeners.Clear();
            _idleSettledListeners.Clear();
            _revivedListeners.Clear();
            _charged.Clear();
            _countdowns.Clear();
            Energy = 0;
            HasPendingPopup = false;
            Reroll?.Reset();
        }

        // ─── Energy (spec §6.3) ──────────────────────────────────────────────

        // Không lưu cờ Blocked: ring đầy + eligible < 3 thì chờ lần nhận Energy kế tiếp để kiểm tra lại.
        public EnergyGainResult GainEnergy(int amount, Func<int> countEligible)
        {
            bool wasFull = Energy >= MaxEnergy;

            if (OwnedCount >= MaxRelics)
            {
                Energy = MaxEnergy;
                return wasFull ? EnergyGainResult.MaxRelicTooltip : EnergyGainResult.None;
            }

            Energy = Math.Min(MaxEnergy, Energy + Math.Max(0, amount));
            if (Energy < MaxEnergy)
                return EnergyGainResult.None;

            if (countEligible != null && RelicRoller.CanOpenPopup(countEligible()))
            {
                HasPendingPopup = true;
                return EnergyGainResult.PopupPending;
            }

            return wasFull ? EnergyGainResult.MaxRelicTooltip : EnergyGainResult.None;
        }

        public bool TryConsumePendingPopup()
        {
            if (!HasPendingPopup)
                return false;

            HasPendingPopup = false;
            return true;
        }

        public void ClearPendingPopup() => HasPendingPopup = false;

        public void OnRelicChosen()
        {
            HasPendingPopup = false;
            Energy = OwnedCount >= MaxRelics ? MaxEnergy : 0;
        }

        // ─── Preview (thuần, không đổi state) ────────────────────────────────

        public int PreviewKillReward(int baseReward, in KillContext ctx)
        {
            if (baseReward <= 0)
                return baseReward;

            int value = baseReward;
            for (int i = 0; i < _killModifiers.Count; i++)
                value = _killModifiers[i].ModifyKillReward(value, ctx);

            return value;
        }

        public PowerValue PreviewItemValue(PowerValue baseValue, in ItemContext ctx)
        {
            var value = baseValue;
            for (int i = 0; i < _itemModifiers.Count; i++)
                value = _itemModifiers[i].ModifyItemValue(value, ctx);

            return value;
        }

        public PowerValue PreviewRewardRoomPower(PowerValue baseValue, in RewardRoomContext ctx)
        {
            var value = baseValue;
            for (int i = 0; i < _rewardRoomModifiers.Count; i++)
                value = _rewardRoomModifiers[i].ModifyRewardRoomPower(value, ctx);

            return value;
        }

        public int PreviewBombDelta(int delta)
        {
            int value = delta;
            for (int i = 0; i < _bombModifiers.Count; i++)
                value = _bombModifiers[i].ModifyBombDelta(value);

            return value;
        }

        public IRelicChargedAction FindPendingCharged()
        {
            for (int i = 0; i < _charged.Count; i++)
            {
                if (_charged[i].Charges > 0)
                    return _charged[i];
            }

            return null;
        }

        public IRelicCountdown FindActiveCountdown()
        {
            for (int i = 0; i < _countdowns.Count; i++)
            {
                if (_countdowns[i].IsCountdownActive)
                    return _countdowns[i];
            }

            return null;
        }

        // ─── Commit (chỉ listener đổi state) ─────────────────────────────────

        public void CommitKill(in KillContext ctx)
        {
            if (!ctx.IsRewarded)
                return;

            for (int i = 0; i < _killListeners.Count; i++)
                _killListeners[i].OnEnemyKilled(ctx);
        }

        public void CommitWeaponReceived(in WeaponContext ctx)
        {
            for (int i = 0; i < _weaponListeners.Count; i++)
                _weaponListeners[i].OnWeaponReceived(ctx);
        }

        public void NotifyPhaseEntered(int phaseIndex)
        {
            for (int i = 0; i < _phaseListeners.Count; i++)
                _phaseListeners[i].OnPhaseEntered(phaseIndex);
        }

        public void CommitItemApplied(in ItemAppliedContext ctx)
        {
            for (int i = 0; i < _itemAppliedListeners.Count; i++)
                _itemAppliedListeners[i].OnItemApplied(ctx);
        }

        public void CommitNodePowerEffect(in NodeContext ctx)
        {
            for (int i = 0; i < _nodePowerListeners.Count; i++)
                _nodePowerListeners[i].OnNodePowerEffect(ctx);
        }

        public void CommitNodeInteracted(in NodeContext ctx)
        {
            for (int i = 0; i < _nodeInteractedListeners.Count; i++)
                _nodeInteractedListeners[i].OnNodeInteracted(ctx);
        }

        public void NotifyRevived()
        {
            for (int i = 0; i < _revivedListeners.Count; i++)
                _revivedListeners[i].OnRevived();
        }

        // Power chạy nối tiếp giữa các relic; trả tổng delta để caller SetPower 1 lần.
        public int NotifyIdleSettled(int currentPower)
        {
            int power = currentPower;
            for (int i = 0; i < _idleSettledListeners.Count; i++)
                power += _idleSettledListeners[i].OnIdleSettled(new RelicActionContext(power)).Delta;

            return power - currentPower;
        }
    }
}
