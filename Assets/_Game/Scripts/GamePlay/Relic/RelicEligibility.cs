using System.Collections.Generic;

namespace HeroTower.Relic
{
    public readonly struct RelicEligibilityContext
    {
        public readonly IReadOnlyList<RelicDataSO> OverridePool;
        public readonly RelicRunState Run;
        public readonly RelicMechanic AvailableMechanics;

        public RelicEligibilityContext(IReadOnlyList<RelicDataSO> overridePool, RelicRunState run, RelicMechanic availableMechanics)
        {
            OverridePool = overridePool;
            Run = run;
            AvailableMechanics = availableMechanics;
        }
    }

    public static class RelicEligibility
    {
        public static void Collect(IReadOnlyList<RelicDataSO> all, in RelicEligibilityContext ctx, List<RelicDataSO> result)
        {
            result.Clear();

            var pool = ctx.OverridePool ?? all;
            if (pool == null)
                return;

            for (int i = 0; i < pool.Count; i++)
            {
                var relic = pool[i];
                if (relic == null) continue;
                if (ctx.Run != null && ctx.Run.IsOwned(relic.relicId)) continue;
                if ((relic.requiredMechanic & ~ctx.AvailableMechanics) != 0) continue;

                result.Add(relic);
            }
        }
    }
}
