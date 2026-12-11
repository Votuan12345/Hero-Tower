using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Relic;
using HeroTower.Shared;

namespace HeroTower.Editor.PowerBalancer
{
    public struct BalanceRunOptions
    {
        public BalancePolicy Policy;
        public bool TraverseCleared;
        public int RelicCap;
        public BalanceRelicPick RelicPick;
        public bool ClaimAllRv;
        public string OnlyRvKey;
        public BalanceBombScenario Bomb;
        public IReadOnlyList<string> Replay;
        public string DeclineRelicId;
        // Phân tích cặp: popup thứ i chọn đúng ForcedPicks[i]; popup DeclinePopupIndex bỏ qua.
        public IReadOnlyList<string> ForcedPicks;
        public int? DeclinePopupIndex;
    }

    public sealed class BalanceTraceStep
    {
        public int Phase;
        public string NodeKey;
        public int Before;
        public int After;
        public int Energy;
        public string Effects = "";
    }

    // Lần tới node RV: Power trước/sau + tỉ lệ sức mạnh so với enemy còn lại (giới hạn RV, spec §6.3).
    public sealed class BalanceRvVisit
    {
        public int Before;
        public int After;
        public bool Claimed;
        public double EnemyRatio;
        public double TrivialFraction;
    }

    public sealed class BalanceRunResult
    {
        public bool Won;
        public string Reason;
        public int FinalPower;
        public List<int> PhaseEndPower = new();
        public List<string> Relics = new();
        public List<BalanceTraceStep> Trace = new();
        public BalanceRouteSignature Signature = new();
        public Dictionary<string, int> FirstSeenPower = new();
        // "Power lúc tới": Power ngay trước khi tương tác; node không tới thì Power lần cuối node còn là lựa chọn.
        public Dictionary<string, int> ArrivalPower = new();
        public Dictionary<string, BalanceRvVisit> RvVisits = new();
        public List<string> ForkChoices = new();
    }

    // Mô phỏng 1 lượt chơi qua mọi phase theo luật runtime (spec §5).
    public static class BalanceRunSimulator
    {
        public const string ReasonWon = "Hoàn thành goal phase cuối.";
        public const string ReasonCombatLost = "Thua combat (Power ≤ tổng Power node).";
        public const string ReasonItemLethal = "Item làm Power về 0.";
        public const string ReasonAmbush = "Phục kích làm Power về 0.";
        public const string ReasonBomber = "Nổ Bomber làm Power về 0.";
        public const string ReasonRanged = "Range Enemy bắn làm Power về 0.";
        public const string ReasonStuck = "Kẹt: không còn lựa chọn an toàn / tới được.";
        public const string ReasonStepLimit = "Vượt giới hạn bước trong phase.";
        public const string ReasonOverflow = "overflow";
        public const string ReasonNoGoal = "Hết phase mà không tới goal.";
        public const string ReasonReplay = "Replay: không đi tiếp được theo chuỗi node cũ.";

        private sealed class Context
        {
            public BalanceLevel Level;
            public BalanceRunOptions Options;
            public BalanceConfigSO Config;
            public Random Rng;
            public int RunSeed;
            public BalanceRelicSession Session;
            public BalanceRunResult Result;
            public BalancePhaseState State;
            public bool HasSword;
            public bool HasBow;
            public int ReplayIndex;
            public Dictionary<string, int> LastSeen = new();
            public int PopupIndex;
            public bool ReplayBroken;
            // Thứ tự node đã tới (kể cả node relic đưa player tới) — dựng đường tới đích cho chữ ký hướng.
            public List<(int phase, string id)> Visited = new();
        }

        public static BalanceRunResult Run(BalanceLevel level, in BalanceRunOptions options, BalanceConfigSO config, Random rng)
        {
            int cap = level.IsMultiPhase ? Math.Max(0, options.RelicCap) : 0;
            var ctx = new Context
            {
                Level = level,
                Options = options,
                Config = config,
                // Mỗi lượt chỉ rút 1 số từ rng chung → các lượt không phụ thuộc nhau; mỗi phase lấy seed riêng từ số này.
                RunSeed = rng.Next(),
                Result = new BalanceRunResult(),
                Session = new BalanceRelicSession(level.StartPower, level.Database != null ? level.Database.MaxEnergy : 10, cap)
            };

            try
            {
                RunPhases(ctx);
            }
            catch (OverflowException)
            {
                ctx.Result.Won = false;
                ctx.Result.Reason = ReasonOverflow;
            }

            if (ctx.Result.Won)
            {
                foreach (var phase in level.Phases)
                {
                    var visited = ctx.Visited.Where(v => v.phase == phase.Index).Select(v => v.id).ToList();
                    if (visited.Count > 0)
                        ctx.Result.Signature.SetPath(phase.Index, BalanceRouteSignature.BuildPath(phase, visited));
                }
            }

            foreach (var pair in ctx.LastSeen)
            {
                if (!ctx.Result.ArrivalPower.ContainsKey(pair.Key))
                    ctx.Result.ArrivalPower[pair.Key] = pair.Value;
            }

            ctx.Result.FinalPower = ctx.Session.Power;
            return ctx.Result;
        }

        private static void RunPhases(Context ctx)
        {
            var result = ctx.Result;

            foreach (var source in ctx.Level.Phases)
            {
                // Bản sao phase: giá trị enemy có thể đổi trong lượt (Power Sacrifice).
                var phase = source.Clone();
                ctx.State = new BalancePhaseState(phase);
                // Seed riêng từng phase: sửa phase trước (thêm/bớt lựa chọn) không làm lệch chuỗi random của phase sau.
                ctx.Rng = new Random(PhaseSeed(ctx.RunSeed, phase.Index));
                ctx.Session.EnterPhase(phase.Index);
                bool isLast = phase.Index == ctx.Level.Phases.Count - 1;
                bool forkRecorded = false;
                int steps = 0;

                while (true)
                {
                    if (++steps > ctx.Config.maxStepsPerPhase)
                    {
                        result.Reason = ReasonStepLimit;
                        return;
                    }

                    var choices = ctx.State.Choices(ctx.Options.TraverseCleared);
                    foreach (var choice in choices)
                    {
                        if (!result.FirstSeenPower.ContainsKey(choice.Key))
                            result.FirstSeenPower[choice.Key] = ctx.Session.Power;
                        ctx.LastSeen[choice.Key] = ctx.Session.Power;
                    }

                    var node = ctx.Options.Replay != null
                        ? NextReplay(ctx, choices)
                        : BalancePlayerPolicy.Choose(choices, ctx.State, ctx.Session.Power, ctx.HasSword, ctx.Options.Policy, ctx.Config, ctx.Rng, ctx.HasBow);
                    if (node == null && ctx.Options.Replay != null)
                    {
                        result.Reason = ReasonReplay;
                        return;
                    }

                    if (node == null)
                    {
                        result.Reason = ReasonStuck;
                        return;
                    }

                    if (!forkRecorded && choices.Count >= 2)
                    {
                        forkRecorded = true;
                        result.ForkChoices.Add(node.Key);
                    }

                    var step = new BalanceTraceStep { Phase = phase.Index, NodeKey = node.Key, Before = ctx.Session.Power };
                    result.Trace.Add(step);
                    ctx.Visited.Add((phase.Index, node.Id));
                    result.ArrivalPower[node.Key] = step.Before;
                    ctx.State.Current = node.Id;

                    if (node.Has(BalanceEntityKind.PhaseDoor))
                    {
                        step.After = ctx.Session.Power;
                        result.PhaseEndPower.Add(ctx.Session.Power);
                        break;
                    }

                    ctx.Session.NodeInteracted(node.Id);
                    string failure = Interact(ctx, node, step);
                    ctx.State.Consumed.Add(node.Id);

                    if (failure != null)
                    {
                        step.After = ctx.Session.Power;
                        result.Reason = failure;
                        return;
                    }

                    if (node.IsGoal(phase.LevelType))
                    {
                        if (isLast)
                        {
                            step.After = ctx.Session.Power;
                            step.Energy = ctx.Session.Run.Energy;
                            result.PhaseEndPower.Add(ctx.Session.Power);
                            result.Won = true;
                            result.Reason = ReasonWon;
                            return;
                        }

                        ctx.State.GoalDone = true;
                    }

                    failure = AfterArrival(ctx, node, step);
                    if (failure != null)
                    {
                        step.After = ctx.Session.Power;
                        result.Reason = failure;
                        return;
                    }

                    ctx.Session.Settle();
                    bool wonByRelic = RunIdleQueue(ctx, step, isLast);
                    step.After = ctx.Session.Power;
                    step.Energy = ctx.Session.Run.Energy;

                    if (ctx.ReplayBroken)
                    {
                        result.Reason = ReasonReplay;
                        return;
                    }

                    if (wonByRelic)
                    {
                        result.PhaseEndPower.Add(ctx.Session.Power);
                        result.Won = true;
                        result.Reason = ReasonWon;
                        return;
                    }
                }
            }

            result.Reason = ReasonNoGoal;
        }

        public static int PhaseSeed(int runSeed, int phaseIndex) => unchecked(runSeed ^ (phaseIndex + 1) * (int)0x9E3779B1);

        // Thứ tự trong node: combat → item → Reward Room → phục kích → Lever. Trả lý do thua hoặc null.
        private static string Interact(Context ctx, BalanceNode node, BalanceTraceStep step)
        {
            var session = ctx.Session;
            var result = ctx.Result;
            var resolved = node.Resolved();

            if (node.HasCombat)
            {
                var enemies = node.Entities.Where(e => e.IsEnemy).ToList();
                if (!session.Combat(enemies, EnergyForTier(ctx), () => Eligible(ctx).Count, KillSource.Combat))
                    return ReasonCombatLost;
            }

            var items = new List<BalanceEntity>();
            bool hasRv = false;
            foreach (var entity in resolved)
            {
                if (entity.Kind != BalanceEntityKind.Item) continue;

                if (entity.IsRv)
                {
                    hasRv = true;
                    if (!ClaimsRv(ctx.Options, node)) continue;
                }

                items.Add(entity);
            }

            if (items.Count > 0)
            {
                if (!session.Items(items, node.Id, out bool sword, ctx.HasBow))
                    return ReasonItemLethal;

                var weapon = items.Find(i => i.IsWeapon);
                if (weapon != null)
                {
                    ctx.HasSword = sword;
                    ctx.HasBow = weapon.IsBow;
                }
            }

            if (hasRv)
                result.RvVisits[node.Key] = BuildRvVisit(ctx, node, step.Before);

            foreach (var entity in resolved)
            {
                switch (entity.Kind)
                {
                    case BalanceEntityKind.RewardRoom:
                    {
                        session.RewardRoom(entity, node.Id, out bool? sword);
                        if (sword.HasValue)
                        {
                            ctx.HasSword = sword.Value;
                            ctx.HasBow = LastRewardWeaponIsBow(entity);
                        }
                        break;
                    }

                    case BalanceEntityKind.Ambush:
                        if (!ctx.HasSword && !session.ApplyDamage(entity.AmbushPower, false))
                            return ReasonAmbush;

                        session.AmbushKill(entity, EnergyForTier(ctx), () => Eligible(ctx).Count);
                        step.Effects += ctx.HasSword ? " Phục kích: phản đòn." : $" Phục kích: -{entity.AmbushPower}.";
                        break;

                    case BalanceEntityKind.Lever:
                        ctx.State.ActiveTriggers.Add(entity.LeverTriggerId);
                        break;
                }
            }

            return null;
        }

        // Sau tương tác: nổ Bomber (theo kịch bản) rồi Range Enemy bắn (RangeEnemyEntity.ResolveAttackersOnArrival).
        private static string AfterArrival(Context ctx, BalanceNode node, BalanceTraceStep step)
        {
            if (ctx.Options.Bomb == BalanceBombScenario.TakeHitAfterCombat)
            {
                foreach (var bomber in node.Entities.Where(e => e.IsEnemy && e.BombRadius > 0f))
                {
                    step.Effects += $" Bomber nổ: -{bomber.Value}.";
                    if (!ctx.Session.ApplyDamage(bomber.Value, true))
                        return ReasonBomber;
                }
            }

            foreach (var other in ctx.State.Phase.Nodes.Values)
            {
                if (ctx.State.Consumed.Contains(other.Id)) continue;

                foreach (var ranged in other.Entities.Where(e => e.IsEnemy && e.RangedRadius > 0))
                {
                    int distance = ctx.State.HopDistance(other.Id, ctx.State.Current);
                    if (distance < 1 || distance > ranged.RangedRadius) continue;

                    int damage = Math.Max(0, ranged.RangedDamage >= 0 ? ranged.RangedDamage : ranged.Value);
                    step.Effects += $" Range {other.Id}: -{damage}.";
                    if (!ctx.Session.ApplyDamage(damage, false))
                        return ReasonRanged;
                }
            }

            return null;
        }

        // RelicManager.RunIdleQueueAsync: Debt (đã Settle) → Popup → Last Resort, mỗi lượt Idle tối đa 1 việc.
        // Trả true khi Last Resort hạ Boss goal của phase cuối (thắng level).
        private static bool RunIdleQueue(Context ctx, BalanceTraceStep step, bool isLast)
        {
            if (ctx.Session.Cap <= 0) return false;

            var run = ctx.Session.Run;
            if (run.HasPendingPopup)
            {
                var eligible = Eligible(ctx);
                if (!RelicRoller.CanOpenPopup(eligible.Count))
                {
                    run.ClearPendingPopup();
                }
                else if (run.TryConsumePendingPopup())
                {
                    OpenPopup(ctx, eligible, step);
                    return false;
                }
            }

            return TryLastResort(ctx, step, isLast);
        }

        private static void OpenPopup(Context ctx, List<RelicDataSO> eligible, BalanceTraceStep step)
        {
            int popup = ctx.PopupIndex++;

            // Phân tích cặp: đi lại đúng các lá đã chọn của lượt gốc, bỏ qua đúng popup DeclinePopupIndex.
            if (ctx.Options.ForcedPicks != null)
            {
                // Popup thừa (có ít relic hơn nên mở thêm popup lượt gốc không có) cũng không nhận: đối chứng không được thêm relic.
                if (popup == ctx.Options.DeclinePopupIndex || popup >= ctx.Options.ForcedPicks.Count)
                {
                    ctx.Session.Run.OnRelicChosen();
                    step.Effects += " Popup: bỏ qua (đối chứng).";
                    return;
                }

                var forced = eligible.Find(r => r.relicId == ctx.Options.ForcedPicks[popup]);
                if (forced == null)
                {
                    ctx.ReplayBroken = true;
                    return;
                }

                Take(ctx, forced, step, "ép theo lượt gốc");
                return;
            }

            var offered = new List<RelicDataSO>();
            RelicRoller.Roll(eligible, null, ctx.Rng, offered);
            string cards = string.Join(",", offered.Select(r => r.relicId));

            // Phân tích cặp (Task 8): lượt đối chứng bỏ qua đúng lần nhận relic này.
            if (ctx.Options.DeclineRelicId != null && offered.Exists(r => r.relicId == ctx.Options.DeclineRelicId))
            {
                ctx.Session.Run.OnRelicChosen();
                step.Effects += $" Popup [{cards}]: bỏ qua (đối chứng).";
                return;
            }

            var pick = ctx.Options.RelicPick == BalanceRelicPick.BestImmediate
                ? PickBestImmediate(offered, ctx)
                : offered[ctx.Rng.Next(offered.Count)];

            Take(ctx, pick, step, $"[{cards}]");
        }

        private static void Take(Context ctx, RelicDataSO pick, BalanceTraceStep step, string detail)
        {
            var runtime = ctx.Session.Acquire(pick);
            ctx.Result.Relics.Add(pick.relicId);
            ctx.Result.Signature.AddRelic(pick.relicId);
            step.Effects += $" Popup {detail}: chọn {pick.relicId}.";

            // Power Sacrifice: enemy ở node tới được (MapReachability) giảm, chỉ áp khi nhỏ hơn.
            if (runtime is IRelicEnemyPowerEffect weaken)
            {
                foreach (var node in ctx.State.Choices(true))
                {
                    foreach (var enemy in node.Entities.Where(e => e.IsEnemy))
                    {
                        int weakened = weaken.ModifyEnemyPower(enemy.Value);
                        if (weakened < enemy.Value)
                            enemy.Value = weakened;
                    }
                }
            }
        }

        // Chọn lá cho thay đổi Power tức thì lớn nhất (relic không có hiệu ứng tức thì = 0); hoà → ngẫu nhiên.
        private static RelicDataSO PickBestImmediate(List<RelicDataSO> offered, Context ctx)
        {
            int best = int.MinValue;
            var ties = new List<RelicDataSO>();
            foreach (var relic in offered)
            {
                int delta = relic.CreateRuntime() is IRelicInstantEffect instant
                    ? instant.Apply(new RelicActionContext(ctx.Session.Power)).Delta
                    : 0;

                if (delta > best)
                {
                    best = delta;
                    ties.Clear();
                }

                if (delta == best)
                    ties.Add(relic);
            }

            return ties[ctx.Rng.Next(ties.Count)];
        }

        // Last Resort: dùng charge khi có node enemy kề mà đánh thường không thắng (chính sách tool; runtime cho player chọn).
        // Như BoosterManager.ExecuteDivineSwordAsync: hạ enemy → player đi vào node (không tương tác, Range không bắn)
        // → node có Princess thì vào SaveTheGirl ngay → hết sequence chạy lại hàng đợi Idle.
        private static bool TryLastResort(Context ctx, BalanceTraceStep step, bool isLast)
        {
            if (ctx.Session.Run.FindPendingCharged() == null) return false;

            var current = ctx.State.Phase.Nodes[ctx.State.Current];
            var target = ctx.State.Choices(ctx.Options.TraverseCleared)
                .FirstOrDefault(n => n.HasCombat && current.Neighbors.Contains(n.Id) && ctx.Session.Power <= n.TotalEnemyPower);
            if (target == null) return false;

            var enemies = target.Entities.Where(e => e.IsEnemy).ToList();
            if (!ctx.Session.Combat(enemies, EnergyForTier(ctx), () => Eligible(ctx).Count, KillSource.LastResort))
                return false;

            bool wasGoal = target.IsGoal(ctx.State.Phase.LevelType);
            bool princess = target.Has(BalanceEntityKind.Princess);
            target.Entities.RemoveAll(e => e.IsEnemy);
            ctx.Visited.Add((target.Phase, target.Id));
            ctx.State.Current = target.Id;
            step.Effects += $" Last Resort hạ {target.Id} (player vào node).";

            // Boss goal (level Boss) chết hoặc node có Princess → hoàn thành goal; entity khác còn lại thì node chưa xử lý.
            bool goalNow = princess || wasGoal && !target.IsGoal(ctx.State.Phase.LevelType);
            if (target.Entities.Count == 0 || goalNow)
                ctx.State.Consumed.Add(target.Id);

            if (goalNow)
            {
                if (isLast) return true;
                ctx.State.GoalDone = true;
            }

            ctx.Session.Settle();
            return RunIdleQueue(ctx, step, isLast);
        }

        private static List<RelicDataSO> Eligible(Context ctx)
        {
            var available = RelicMechanic.None;
            foreach (var node in ctx.State.Phase.Nodes.Values)
            {
                if (!ctx.State.Consumed.Contains(node.Id))
                    available |= Mechanics(node);
            }

            // RelicManager: ContentTracker phase hiện tại | PhaseContentScanner.Scan(NextConfig) — chỉ phase kế.
            int next = ctx.State.Phase.Index + 1;
            if (next < ctx.Level.Phases.Count)
            {
                foreach (var node in ctx.Level.Phases[next].Nodes.Values)
                    available |= Mechanics(node);
            }

            var result = new List<RelicDataSO>();
            RelicEligibility.Collect(ctx.Level.Pool, new RelicEligibilityContext(null, ctx.Session.Run, available), result);
            return result;
        }

        // Đi lại đúng chuỗi node cũ (phân tích cặp relic); node không còn hợp lệ / an toàn → null.
        private static BalanceNode NextReplay(Context ctx, List<BalanceNode> choices)
        {
            if (ctx.ReplayIndex >= ctx.Options.Replay.Count) return null;

            string key = ctx.Options.Replay[ctx.ReplayIndex++];
            var node = choices.Find(n => n.Key == key);
            if (node == null || !BalancePlayerPolicy.IsSafe(node, ctx.Session.Power, ctx.HasSword, ctx.HasBow)) return null;

            return node;
        }

        // Như BalanceRelicSession.RewardRoom: vũ khí nhận sau cùng là vũ khí đang cầm.
        private static bool LastRewardWeaponIsBow(BalanceEntity room)
        {
            bool bow = false;
            foreach (var reward in room.Rewards)
            {
                var item = reward != null && reward.IsPowerMode && reward.rewardType == HeroTower.Entities.RewardRoomRewardType.Item ? reward.itemData : null;
                if (item != null && item.IsWeapon)
                    bow = item.weaponData.weaponType == WeaponType.Bow;
            }

            return bow;
        }

        public static RelicMechanic Mechanics(BalanceNode node)
        {
            var mechanics = RelicMechanic.None;
            foreach (var entity in node.Entities)
            {
                if (entity.Data != null)
                    mechanics |= RelicMechanicClassifier.Classify(entity.Data, entity.ItemType, entity.IsRv);
            }

            return mechanics;
        }

        // Enemy còn lại = node chưa xử lý của phase hiện tại + mọi phase sau.
        private static BalanceRvVisit BuildRvVisit(Context ctx, BalanceNode node, int before)
        {
            var remaining = new List<int>();
            foreach (var other in ctx.State.Phase.Nodes.Values)
            {
                if (other.HasCombat && !ctx.State.Consumed.Contains(other.Id))
                    remaining.Add(other.TotalEnemyPower);
            }

            foreach (var phase in ctx.Level.Phases)
            {
                if (phase.Index <= ctx.State.Phase.Index) continue;
                foreach (var other in phase.Nodes.Values)
                {
                    if (other.HasCombat)
                        remaining.Add(other.TotalEnemyPower);
                }
            }

            int power = ctx.Session.Power;
            return new BalanceRvVisit
            {
                Before = before,
                After = power,
                Claimed = ClaimsRv(ctx.Options, node),
                EnemyRatio = remaining.Count == 0 ? 0 : (double)power / Math.Max(1, remaining.Max()),
                TrivialFraction = remaining.Count == 0 ? 0 : (double)remaining.Count(v => power >= v * 2d) / remaining.Count
            };
        }

        private static bool ClaimsRv(in BalanceRunOptions options, BalanceNode node) =>
            options.OnlyRvKey != null ? options.OnlyRvKey == node.Key : options.ClaimAllRv;

        private static Func<EnemyEnergyTier, int> EnergyForTier(Context ctx)
        {
            var database = ctx.Level.Database;
            if (database == null || ctx.Session.Cap <= 0) return null;
            return database.GetEnergyForTier;
        }
    }
}
