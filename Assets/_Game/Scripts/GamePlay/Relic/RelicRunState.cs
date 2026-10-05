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
    }
}
