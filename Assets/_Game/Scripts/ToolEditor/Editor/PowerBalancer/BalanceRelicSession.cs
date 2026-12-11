using System;
using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Relic;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    // Bọc RelicRunState runtime: Preview → đổi Power → Commit đúng thứ tự như RelicManager / InteractionResolver.
    // Không tạo manager, entity, scene hay EventBus event.
    public sealed class BalanceRelicSession
    {
        public BalanceRelicSession(int power, int maxEnergy, int cap)
        {
            Power = power;
            Cap = cap;
            Run = new RelicRunState(Mathf.Max(1, maxEnergy), cap);
        }

        public RelicRunState Run { get; }
        public int Power { get; private set; }
        public int Phase { get; private set; }
        public int Cap { get; }

        public void SetPower(int value) => Power = value;

        public void EnterPhase(int phase)
        {
            Phase = phase;
            Run.NotifyPhaseEntered(phase);
        }

        // Forbidden Power (D16): node user bấm tới có kết quả ≠ Empty.
        public void NodeInteracted(string nodeId) => Run.CommitNodeInteracted(new NodeContext(nodeId, Phase));

        public bool Combat(IReadOnlyList<BalanceEntity> enemies, Func<EnemyEnergyTier, int> energyForTier, Func<int> countEligible, KillSource source)
        {
            int total = 0;
            foreach (var enemy in enemies)
                total = checked(total + enemy.Value);

            if (source == KillSource.LastResort)
            {
                var charged = Run.FindPendingCharged();
                if (charged == null) return false;

                Power = Mathf.Max(1, Power - charged.Resolve(Power, total).PlayerCost);
                charged.ConsumeCharge();
            }
            else if (Power <= total)
            {
                return false;
            }

            int reward;
            if (source == KillSource.LastResort)
            {
                // BoosterManager.ExecuteDivineSwordAsync: preview từng enemy (trước mọi commit) rồi cộng tổng.
                reward = 0;
                foreach (var enemy in enemies)
                    reward = checked(reward + Run.PreviewKillReward(enemy.Value, new KillContext(null, enemy.Value, enemy.Tier, Phase, source)));
            }
            else
            {
                // InteractionResolver: modifier chạy 1 lần trên tổng Power node (enemy đầu làm context).
                var first = enemies.Count > 0 ? enemies[0].Tier : EnemyEnergyTier.I;
                reward = Run.PreviewKillReward(total, new KillContext(null, total, first, Phase, source));
            }

            Power = checked(Power + reward);

            // RelicManager.ReportEnemyDefeated: mỗi enemy một kill + Energy theo tier.
            foreach (var enemy in enemies)
                CommitKill(enemy.Value, enemy.Tier, source, energyForTier, countEligible);

            return true;
        }

        // Spec D25: kill phục kích = thưởng gốc 0 → chỉ Energy.
        public void AmbushKill(BalanceEntity ambush, Func<EnemyEnergyTier, int> energyForTier, Func<int> countEligible) =>
            CommitKill(0, ambush.Tier, KillSource.Ambush, energyForTier, countEligible);

        // Mọi item của node: preview + áp từng món, commit sau vòng lặp (giống CollectItems). false = Power ≤ 0.
        public bool Items(IReadOnlyList<BalanceEntity> items, string nodeId, out bool equippedSword, bool hasBow = false)
        {
            equippedSword = false;
            var applied = new List<ItemAppliedContext>();
            ItemDataSO receivedWeapon = null;
            bool weaponEquipped = false;
            bool hasPowerEffect = false;

            foreach (var item in items)
            {
                if (item.ItemType == ItemType.Key) continue;

                int before = Power;
                bool negative = item.ItemType == ItemType.DeBuff;
                int magnitude = Mathf.Abs(item.Value);
                var value = item.ItemType == ItemType.Multiplier
                    ? PowerValue.Multiplier(magnitude)
                    : PowerValue.Additive(negative ? -magnitude : magnitude);

                value = Run.PreviewItemValue(value, new ItemContext(null, item.IsWeapon, negative, Phase));

                // Bẫy bom: modifier Item trước, rồi Boom Master đảo dấu.
                if (item.IsBombTrap && negative && !value.IsMultiplier)
                    value = PowerValue.Additive(Run.PreviewBombDelta(value.Delta));

                // BowTrapInteraction: cầm Bow thì bẫy bị bắn từ xa; chỉ bẫy bom đã đảo thành cộng (Boom Master) mới đổi Power.
                if (hasBow && item.IsTrap && !(item.IsBombTrap && !value.IsMultiplier && value.Delta > 0))
                    continue;

                Power = Apply(value);
                if (Power <= 0) return false;

                // PlayerInteractionHandler.CollectItems: gating theo giá trị SO (không theo override / delta sau modifier).
                var data = item.Data as ItemDataSO;
                bool powerItem = data != null
                    ? data.value != 0 || data.IsWeapon
                    : item.IsWeapon || value.IsMultiplier || value.Delta != 0;
                if (powerItem)
                {
                    applied.Add(new ItemAppliedContext(data, Power - before, negative));
                    hasPowerEffect = true;
                }

                if (item.IsWeapon && !weaponEquipped)
                {
                    weaponEquipped = true;
                    equippedSword = item.IsSword;
                    receivedWeapon = item.Data as ItemDataSO;
                }
            }

            foreach (var ctx in applied)
                Run.CommitItemApplied(ctx);

            if (weaponEquipped)
                Run.CommitWeaponReceived(new WeaponContext(receivedWeapon, WeaponSource.Map));

            if (hasPowerEffect)
                Run.CommitNodePowerEffect(new NodeContext(nodeId, Phase));

            return true;
        }

        // equippedSword: null = không nhận vũ khí; có vũ khí thì thay vũ khí cũ (PlayerController.SetWeapon).
        public void RewardRoom(BalanceEntity room, string nodeId, out bool? equippedSword)
        {
            equippedSword = null;
            bool powerEffect = false;

            foreach (var reward in room.Rewards)
            {
                if (reward == null || !reward.IsPowerMode) continue;

                var item = reward.rewardType == RewardRoomRewardType.Item ? reward.itemData : null;
                bool isWeapon = item != null && item.IsWeapon;

                if (reward.IsPowerReward)
                {
                    var value = reward.powerMode == RewardRoomPowerMode.Multiply
                        ? PowerValue.Multiplier(Mathf.Max(1, reward.value))
                        : PowerValue.Additive(reward.value);
                    value = Run.PreviewRewardRoomPower(value, new RewardRoomContext(item, isWeapon, Phase));
                    Power = Mathf.Max(1, Apply(value));
                    powerEffect = true;
                }

                if (isWeapon)
                {
                    equippedSword = item.weaponData.weaponType is WeaponType.Sword or WeaponType.Sword_God;
                    Run.CommitWeaponReceived(new WeaponContext(item, WeaponSource.RewardRoom));
                }
            }

            if (powerEffect)
                Run.CommitNodePowerEffect(new NodeContext(nodeId, Phase));
        }

        public bool ApplyDamage(int damage, bool bomb)
        {
            int delta = bomb ? Run.PreviewBombDelta(-damage) : -damage;
            Power = Mathf.Max(0, checked(Power + delta));
            return Power > 0;
        }

        public void Settle() => Power = checked(Power + Run.NotifyIdleSettled(Power));

        // RelicManager.SelectRelic: delta dương cộng ngay; âm (Power Sacrifice) trừ với sàn 1.
        public RelicRuntime Acquire(RelicDataSO data)
        {
            var runtime = data.CreateRuntime();
            if (!Run.TryAdd(runtime))
                throw new InvalidOperationException($"Không thêm được relic '{data.relicId}' (trùng hoặc đã đủ).");

            if (runtime is IRelicInstantEffect instant)
            {
                int delta = instant.Apply(new RelicActionContext(Power)).Delta;
                Power = delta > 0 ? checked(Power + delta) : Mathf.Max(1, Power + delta);
            }

            Run.OnRelicChosen();
            return runtime;
        }

        private void CommitKill(int baseReward, EnemyEnergyTier tier, KillSource source, Func<EnemyEnergyTier, int> energyForTier, Func<int> countEligible)
        {
            Run.CommitKill(new KillContext(null, baseReward, tier, Phase, source));
            if (Cap > 0 && energyForTier != null)
                Run.GainEnergy(energyForTier(tier), countEligible ?? (() => 0));
        }

        private int Apply(PowerValue value)
        {
            if (!value.IsMultiplier)
                return checked(Power + value.Delta);

            // PowerValue.ApplyTo nhân bằng float rồi FloorToInt: kiểm đúng phép float đó (sát int.MaxValue float làm tròn lên 2^31).
            float product = Power * value.Factor;
            if (float.IsNaN(product) || Mathf.Abs(product) + 0.5f >= 2147483648f)
                throw new OverflowException("Multiplier vượt giới hạn Power.");

            return value.ApplyTo(Power);
        }
    }
}
