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
        // Vòng sóng tâm center nở tới bán kính reach: phần trăm độ nở khi mép vòng chạm point.
        public static float RingHitFraction(Vector2 point, Vector2 center, float reach)
            => reach > 0.0001f ? Mathf.Clamp01(Vector2.Distance(point, center) / reach) : 0f;

        public static float PulseAlpha(float k, float fadeStart)
        {
            if (k >= 1f) return 0f;
            if (k <= fadeStart) return 1f;
            return 1f - Mathf.SmoothStep(0f, 1f, (k - fadeStart) / (1f - fadeStart));
        }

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
