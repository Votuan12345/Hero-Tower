using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Pet
{
    public static class PetTrialPath
    {
        // BFS theo cạnh map, không xét node bị chặn (pet chỉ đi diễn, vd. xác boss còn trên đường). null = không nối.
        public static List<T> FindNodePath<T>(T from, T to, System.Func<T, IEnumerable<T>> neighbors) where T : class
        {
            if (from == null || to == null) return null;

            var parent = new Dictionary<T, T> { [from] = null };
            var queue = new Queue<T>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == to)
                {
                    var path = new List<T>();
                    for (var node = to; node != null; node = parent[node])
                        path.Add(node);
                    path.Reverse();
                    return path;
                }

                foreach (var next in neighbors(current))
                {
                    if (next == null || parent.ContainsKey(next)) continue;
                    parent[next] = current;
                    queue.Enqueue(next);
                }
            }

            return null;
        }

        // Bỏ đoạn cuối dài stopDistance để pet dừng cách điểm cuối (player) đúng khoảng follow.
        public static List<Vector3> TrimEnd(IReadOnlyList<Vector3> route, float stopDistance)
        {
            var path = new List<Vector3>();
            if (route == null || route.Count == 0) return path;

            path.Add(route[0]);
            float keep = Length(route) - Mathf.Max(0f, stopDistance);
            for (int i = 1; i < route.Count && keep > 0f; i++)
            {
                float segment = Vector3.Distance(route[i - 1], route[i]);
                if (segment >= keep)
                {
                    path.Add(Vector3.MoveTowards(route[i - 1], route[i], keep));
                    break;
                }

                path.Add(route[i]);
                keep -= segment;
            }

            return path;
        }

        public static float Length(IReadOnlyList<Vector3> path)
        {
            float length = 0f;
            for (int i = 1; path != null && i < path.Count; i++)
                length += Vector3.Distance(path[i - 1], path[i]);
            return length;
        }

        public static Vector3 Evaluate(IReadOnlyList<Vector3> path, float distance, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (path == null || path.Count == 0) return Vector3.zero;

            for (int i = 1; i < path.Count; i++)
            {
                var from = path[i - 1];
                var to = path[i];
                float segment = Vector3.Distance(from, to);
                if (segment <= 0f) continue;

                direction = (to - from) / segment;
                if (distance <= segment)
                    return from + direction * Mathf.Max(0f, distance);
                distance -= segment;
            }

            return path[path.Count - 1];
        }
    }
}
