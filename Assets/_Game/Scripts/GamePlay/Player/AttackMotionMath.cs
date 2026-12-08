using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Player
{
    public static class AttackMotionMath
    {
        // Dừng cách mục tiêu stopDistance theo trục x; mục tiêu gần hơn thế thì đứng yên.
        public static float ToTargetX(float originX, float targetX, float stopDistance)
        {
            var delta = targetX - originX;
            var travel = Mathf.Abs(delta) - Mathf.Max(0f, stopDistance);
            if (travel <= 0f) return originX;
            return originX + Mathf.Sign(delta) * travel;
        }

        public static float ArcOffset(float t, float height) =>
            height * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));

        public static float PathLength(IReadOnlyList<Vector3> path)
        {
            var length = 0f;
            if (path == null) return length;
            for (var i = 1; i < path.Count; i++) length += Vector3.Distance(path[i - 1], path[i]);
            return length;
        }

        // Bỏ stopDistance cuối path (đo theo độ dài đường đi). Path ngắn hơn thế → chỉ còn điểm đầu.
        public static List<Vector3> TrimEnd(IReadOnlyList<Vector3> path, float stopDistance)
        {
            var result = new List<Vector3>();
            if (path == null || path.Count == 0) return result;

            var keep = PathLength(path) - Mathf.Max(0f, stopDistance);
            result.Add(path[0]);
            if (keep <= 0f) return result;

            for (var i = 1; i < path.Count; i++)
            {
                var segment = Vector3.Distance(path[i - 1], path[i]);
                if (segment >= keep)
                {
                    result.Add(Vector3.Lerp(path[i - 1], path[i], segment > 0f ? keep / segment : 1f));
                    return result;
                }
                keep -= segment;
                result.Add(path[i]);
            }
            return result;
        }

        public static Vector3 Evaluate(IReadOnlyList<Vector3> path, float t)
        {
            if (path == null || path.Count == 0) return Vector3.zero;
            if (path.Count == 1) return path[0];

            var remaining = PathLength(path) * Mathf.Clamp01(t);
            for (var i = 1; i < path.Count; i++)
            {
                var segment = Vector3.Distance(path[i - 1], path[i]);
                if (remaining <= segment)
                    return Vector3.Lerp(path[i - 1], path[i], segment > 0f ? remaining / segment : 1f);
                remaining -= segment;
            }
            return path[^1];
        }
    }
}
