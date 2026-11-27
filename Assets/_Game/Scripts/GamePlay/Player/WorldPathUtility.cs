using UnityEngine;

namespace HeroTower.Player
{
    public static class WorldPathUtility
    {
        public static float Length(Vector3[] path, int fromIndex = 0)
        {
            if (path == null) return 0f;

            float length = 0f;
            for (int i = Mathf.Max(0, fromIndex); i < path.Length - 1; i++)
                length += Vector2.Distance(path[i], path[i + 1]);
            return length;
        }

        // path[0] là chỗ player đang đứng. Nếu chỗ đó nằm sẵn trên đoạn sau của path
        // (đi ngược lại cạnh vừa tới) thì bỏ đoạn đi tới node rồi quay lại.
        public static Vector3[] TrimBacktrack(Vector3[] path, float tolerance)
        {
            if (path == null || path.Length < 3) return path;

            var anchor = path[0];
            float tolSqr = tolerance * tolerance;

            for (int k = path.Length - 2; k >= 1; k--)
            {
                var closest = ClosestOnSegment(anchor, path[k], path[k + 1]);
                if (((Vector2)(closest - anchor)).sqrMagnitude > tolSqr) continue;

                var result = new Vector3[path.Length - k];
                result[0] = anchor;
                System.Array.Copy(path, k + 1, result, 1, path.Length - k - 1);
                return result;
            }

            return path;
        }

        private static Vector3 ClosestOnSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 ab = b - a;
            float lengthSqr = ab.sqrMagnitude;
            if (lengthSqr < 0.0001f) return a;

            float t = Mathf.Clamp01(Vector2.Dot((Vector2)(p - a), ab) / lengthSqr);
            return a + (b - a) * t;
        }
    }
}
