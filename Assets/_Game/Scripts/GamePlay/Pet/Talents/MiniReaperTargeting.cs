using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Pet
{
    public static class MiniReaperTargeting
    {
        public static List<int> Pick(IReadOnlyList<Vector2> positions, Vector2 playerPos, int count, System.Random rng)
        {
            var order = new List<(int index, float sqrDist, double tieBreak)>(positions.Count);
            for (int i = 0; i < positions.Count; i++)
                order.Add((i, (positions[i] - playerPos).sqrMagnitude, rng.NextDouble()));

            order.Sort((a, b) => a.sqrDist != b.sqrDist ? a.sqrDist.CompareTo(b.sqrDist) : a.tieBreak.CompareTo(b.tieBreak));

            var result = new List<int>(Mathf.Min(count, order.Count));
            for (int i = 0; i < order.Count && i < count; i++)
                result.Add(order[i].index);
            return result;
        }
    }

    public static class DragonMath
    {
        public static int ReducePower(int power, int amount) => Mathf.Max(1, power - amount);
    }
}
