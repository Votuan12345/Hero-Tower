using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Player
{
    public readonly struct BowStandSplit
    {
        // Index trong nodePath của node phía sau điểm đứng; -1 = giữ node phía sau của lần đứng trước.
        public readonly int BehindNodeIndex;
        public readonly Vector3[] ToAhead;
        public readonly Vector3[] ToBehind;

        public BowStandSplit(int behindNodeIndex, Vector3[] toAhead, Vector3[] toBehind)
        {
            BehindNodeIndex = behindNodeIndex;
            ToAhead = toAhead;
            ToBehind = toBehind;
        }
    }

    // Điểm đứng bắn = điểm sớm nhất trên đường đi mà khoảng cách chim bay tới quái ≤ tầm bắn
    // và góc bắn (so với phương ngang) nằm trong giới hạn ngắm của cung
    // (bắn xuyên vật cản được, nhưng player chỉ đi trên đường có sẵn).
    public static class BowStandPointPlanner
    {
        private const float SampleStep = 0.1f;
        private const float Epsilon = 0.01f;

        public static bool IsAimAngleAllowed(Vector3 from, Vector3 to, float maxUpDeg, float maxDownDeg)
        {
            var delta = (Vector2)(to - from);
            float angle = Mathf.Atan2(delta.y, Mathf.Abs(delta.x)) * Mathf.Rad2Deg;
            return angle <= maxUpDeg && angle >= -maxDownDeg;
        }

        // preferredMinDistance: không đứng gần hơn mức này nếu còn chỗ khác (tránh đứng dính vào quái).
        // Không có điểm nào đủ góc mà vẫn ≥ preferredMinDistance → lấy điểm có góc lệch ít nhất,
        // miễn lệch ≤ fallbackToleranceDeg; không có nữa mới chịu đứng gần.
        public static Vector3[] Plan(Vector3[] path, float range, float minDistance,
            float maxUpDeg = 89f, float maxDownDeg = 89f, float preferredMinDistance = 0f,
            float fallbackToleranceDeg = 0f)
        {
            if (path == null || path.Length < 2)
                return path;

            var end = path[^1];
            float total = WorldPathUtility.Length(path);
            float travelled = 0f;
            float closeQualified = -1f;
            float bestFallback = -1f;
            float bestExcess = float.MaxValue;

            for (int i = 0; i < path.Length - 1; i++)
            {
                float segment = Vector2.Distance(path[i], path[i + 1]);
                int steps = Mathf.Max(1, Mathf.CeilToInt(segment / SampleStep));

                for (int s = 0; s < steps; s++)
                {
                    float remaining = total - (travelled + segment * s / steps);
                    if (remaining <= minDistance)
                        return ResolveFallback();

                    var point = Vector3.Lerp(path[i], path[i + 1], (float)s / steps);
                    if (Vector2.Distance(point, end) > range)
                        continue;

                    float excess = AimAngleExcess(point, end, maxUpDeg, maxDownDeg);
                    bool farEnough = remaining >= preferredMinDistance;

                    if (excess <= 0f)
                    {
                        if (farEnough) return CutAtRemaining(path, total, remaining);
                        if (closeQualified < 0f) closeQualified = remaining;
                    }
                    else if (farEnough && excess <= fallbackToleranceDeg && excess < bestExcess - Epsilon)
                    {
                        bestExcess = excess;
                        bestFallback = remaining;
                    }
                }

                travelled += segment;
            }

            return ResolveFallback();

            Vector3[] ResolveFallback()
            {
                if (bestFallback >= 0f) return CutAtRemaining(path, total, bestFallback);
                if (closeQualified >= 0f) return CutAtRemaining(path, total, closeQualified);
                return CutAtRemaining(path, total, minDistance);
            }
        }

        private static float AimAngleExcess(Vector3 from, Vector3 to, float maxUpDeg, float maxDownDeg)
        {
            var delta = (Vector2)(to - from);
            float angle = Mathf.Atan2(delta.y, Mathf.Abs(delta.x)) * Mathf.Rad2Deg;
            return Mathf.Max(angle - maxUpDeg, -maxDownDeg - angle);
        }

        public static Vector3[] CutAtRemaining(Vector3[] path, float total, float remaining)
        {
            float target = total - remaining;
            if (target <= Epsilon)
                return new[] { path[0] };

            float travelled = 0f;
            for (int i = 0; i < path.Length - 1; i++)
            {
                float segment = Vector2.Distance(path[i], path[i + 1]);
                if (travelled + segment >= target - Epsilon)
                {
                    float t = segment > 0f ? Mathf.Clamp01((target - travelled) / segment) : 1f;
                    var result = new Vector3[i + 2];
                    Array.Copy(path, result, i + 1);
                    result[^1] = Vector3.Lerp(path[i], path[i + 1], t);
                    return result;
                }

                travelled += segment;
            }

            return path;
        }

        // Index điểm trên path ứng với từng node (tìm tiến dần, gần nhất).
        public static int[] MapNodePointIndices(Vector3[] path, IReadOnlyList<Vector3> nodePositions)
        {
            var result = new int[nodePositions.Count];
            int from = 0;
            for (int j = 0; j < nodePositions.Count; j++)
            {
                int best = from;
                float bestSqr = float.MaxValue;
                for (int i = from; i < path.Length; i++)
                {
                    float sqr = ((Vector2)(path[i] - nodePositions[j])).sqrMagnitude;
                    if (sqr >= bestSqr) continue;
                    bestSqr = sqr;
                    best = i;
                }

                result[j] = best;
                from = best;
            }

            return result;
        }

        // Tách đường đã đi thành: điểm đứng → node đích (ToAhead) và điểm đứng → node phía sau gần nhất (ToBehind).
        public static BowStandSplit Split(Vector3[] fullPath, Vector3[] planned, int[] nodePointIndices,
            Vector3[] previousToBehind)
        {
            if (planned.Length <= 1)
            {
                var toAhead = (Vector3[])fullPath.Clone();
                if (previousToBehind != null)
                    return new BowStandSplit(-1, toAhead, (Vector3[])previousToBehind.Clone());
                return new BowStandSplit(0, toAhead, Slice(fullPath, 0, nodePointIndices[0]));
            }

            int cutSegment = planned.Length - 2;
            var cut = planned[^1];
            var ahead = Prepend(cut, Slice(fullPath, cutSegment + 1, fullPath.Length - 1));

            for (int j = nodePointIndices.Length - 2; j >= 0; j--)
            {
                int index = nodePointIndices[j];
                if (index > cutSegment) continue;

                var back = Slice(fullPath, index, cutSegment);
                Array.Reverse(back);
                return new BowStandSplit(j, ahead, Prepend(cut, back));
            }

            if (previousToBehind != null)
            {
                var back = Slice(fullPath, 0, cutSegment);
                Array.Reverse(back);
                var combined = new List<Vector3> { cut };
                combined.AddRange(back);
                for (int i = 1; i < previousToBehind.Length; i++) combined.Add(previousToBehind[i]);
                return new BowStandSplit(-1, ahead, combined.ToArray());
            }

            return new BowStandSplit(0, ahead,
                Prepend(cut, Slice(fullPath, cutSegment + 1, nodePointIndices[0])));
        }

        private static Vector3[] Slice(Vector3[] path, int from, int toInclusive)
        {
            if (toInclusive < from) return Array.Empty<Vector3>();
            var result = new Vector3[toInclusive - from + 1];
            Array.Copy(path, from, result, 0, result.Length);
            return result;
        }

        private static Vector3[] Prepend(Vector3 first, Vector3[] rest)
        {
            var result = new Vector3[rest.Length + 1];
            result[0] = first;
            rest.CopyTo(result, 1);
            return result;
        }
    }
}
