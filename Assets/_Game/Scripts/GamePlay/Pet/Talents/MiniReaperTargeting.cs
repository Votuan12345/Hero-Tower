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

        // Sóng lan đều: mục tiêu xa nhất trúng đúng lúc hết duration.
        public static float HitDelay(float distance, float maxDistance, float duration)
            => maxDistance > 0.0001f ? Mathf.Clamp01(distance / maxDistance) * duration : 0f;

        public static int FarthestIndex(IReadOnlyList<Vector2> points, Vector2 origin)
        {
            int best = -1;
            float bestSqr = -1f;
            for (int i = 0; i < points.Count; i++)
            {
                float sqr = (points[i] - origin).sqrMagnitude;
                if (sqr > bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        public static Vector3 StandPoint(Vector3 hero, bool faceRight, Vector2 offset)
            => hero + new Vector3(faceRight ? offset.x : -offset.x, offset.y, 0f);
    }
}
