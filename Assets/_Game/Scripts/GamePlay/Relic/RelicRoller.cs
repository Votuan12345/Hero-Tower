using System.Collections.Generic;

namespace HeroTower.Relic
{
    public static class RelicRoller
    {
        public const int ChoiceCount = 3;
        public const int MinEligibleForReroll = 4;

        private static readonly List<RelicDataSO> Buffer = new();

        public static bool CanOpenPopup(int eligible) => eligible >= ChoiceCount;
        public static bool CanReroll(int eligible) => eligible >= MinEligibleForReroll;

        public static void Roll(IReadOnlyList<RelicDataSO> eligible, IReadOnlyList<RelicDataSO> previous,
            System.Random rng, List<RelicDataSO> result)
        {
            result.Clear();
            if (eligible == null || eligible.Count == 0)
                return;

            Buffer.Clear();
            for (int i = 0; i < eligible.Count; i++)
                Buffer.Add(eligible[i]);

            int take = System.Math.Min(ChoiceCount, Buffer.Count);
            for (int i = 0; i < take; i++)
            {
                int j = rng.Next(i, Buffer.Count);
                (Buffer[i], Buffer[j]) = (Buffer[j], Buffer[i]);
                result.Add(Buffer[i]);
            }

            if (previous != null && eligible.Count >= MinEligibleForReroll && AllContainedIn(result, previous))
                ReplaceOneWithOutsider(eligible, previous, rng, result);

            Buffer.Clear();
        }

        private static bool AllContainedIn(List<RelicDataSO> rolled, IReadOnlyList<RelicDataSO> previous)
        {
            for (int i = 0; i < rolled.Count; i++)
            {
                if (!Contains(previous, rolled[i]))
                    return false;
            }

            return true;
        }

        private static void ReplaceOneWithOutsider(IReadOnlyList<RelicDataSO> eligible, IReadOnlyList<RelicDataSO> previous,
            System.Random rng, List<RelicDataSO> result)
        {
            Buffer.Clear();
            for (int i = 0; i < eligible.Count; i++)
            {
                if (!Contains(previous, eligible[i]))
                    Buffer.Add(eligible[i]);
            }

            if (Buffer.Count == 0)
                return;

            result[rng.Next(result.Count)] = Buffer[rng.Next(Buffer.Count)];
        }

        private static bool Contains(IReadOnlyList<RelicDataSO> list, RelicDataSO relic)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == relic)
                    return true;
            }

            return false;
        }
    }
}
