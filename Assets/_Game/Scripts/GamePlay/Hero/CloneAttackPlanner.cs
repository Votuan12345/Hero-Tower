using System;
using System.Collections.Generic;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Hero
{
    public readonly struct CloneStepPlan
    {
        public readonly WeaponAttackStep Step;
        public readonly float StartTime;

        public CloneStepPlan(WeaponAttackStep step, float startTime)
        {
            Step = step;
            StartTime = startTime;
        }
    }

    public sealed class ClonePlan
    {
        public int Index { get; }
        public CloneAttackEntry Entry { get; }
        public float AppearTime { get; }
        public IReadOnlyList<CloneStepPlan> Steps { get; }
        public float EndTime { get; }
        // Bản sao hit event; delay = giây tính từ đầu step chứa phân thân.
        public IReadOnlyList<AttackHitEvent> Hits { get; }

        public ClonePlan(int index, CloneAttackEntry entry, float appearTime, IReadOnlyList<CloneStepPlan> steps,
            float endTime, IReadOnlyList<AttackHitEvent> hits)
        {
            Index = index;
            Entry = entry;
            AppearTime = appearTime;
            Steps = steps;
            EndTime = endTime;
            Hits = hits;
        }
    }

    public static class CloneAttackPlanner
    {
        // animDuration trả < 0 khi skeleton không có anim: step đó và hit của nó bị bỏ.
        public static IReadOnlyList<ClonePlan> Build(CloneAttackConfigSO config, Func<string, float> animDuration)
        {
            var plans = new List<ClonePlan>();
            if (config?.clones == null || animDuration == null) return plans;

            var speed = Mathf.Max(0.01f, config.animSpeed);
            for (int i = 0; i < config.clones.Count; i++)
            {
                var entry = config.clones[i];
                var sequence = entry?.attackWeapon != null ? entry.attackWeapon.GetAttackSequence(entry.attackVariant) : null;
                if (sequence?.steps == null) continue;

                var steps = new List<CloneStepPlan>();
                var hurtHits = new List<(float time, AttackHitEvent hit)>();
                var t = entry.appearDelay;

                foreach (var step in sequence.steps)
                {
                    if (step == null || string.IsNullOrEmpty(step.animationName)) continue;
                    var duration = animDuration(step.animationName);
                    if (duration < 0f) continue;

                    steps.Add(new CloneStepPlan(step, t));
                    if (step.hitEvents != null)
                        foreach (var hit in step.hitEvents)
                            if (hit != null && hit.playTargetHurt)
                                hurtHits.Add((t + hit.delay / speed, hit));

                    t += duration / speed;
                }

                if (steps.Count == 0) continue;
                plans.Add(new ClonePlan(i, entry, entry.appearDelay, steps, t, SelectHits(entry, hurtHits)));
            }

            return plans;
        }

        public static int CountHits(IReadOnlyList<ClonePlan> plans)
        {
            var count = 0;
            if (plans == null) return count;
            foreach (var plan in plans) count += plan.Hits.Count;
            return count;
        }

        private static List<AttackHitEvent> SelectHits(CloneAttackEntry entry, List<(float time, AttackHitEvent hit)> hurtHits)
        {
            var result = new List<AttackHitEvent>();
            if (entry.hitMode == CloneHitMode.None || hurtHits.Count == 0) return result;

            hurtHits.Sort((a, b) => a.time.CompareTo(b.time));
            if (entry.hitMode == CloneHitMode.MainOnly)
                hurtHits.RemoveRange(0, hurtHits.Count - 1);

            foreach (var (time, hit) in hurtHits)
            {
                var copy = hit.Copy();
                copy.delay = time;
                if (entry.overrideFeel) copy.feelType = entry.feelType;
                result.Add(copy);
            }
            return result;
        }
    }
}
