#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Editor
{
    public enum LineAxis { X, Y }

    public struct LineStep
    {
        public Vector2Int cell;
        public Vector2 remainder;
    }

    public static class TerrainLineDrag
    {
        public static (LineAxis axis, List<LineStep> steps) Steps(Vector2Int start, Vector2Int mouse, Vector2 step, bool includeStart)
        {
            var d = mouse - start;
            var axis = Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? LineAxis.X : LineAxis.Y;
            var dir = axis == LineAxis.X ? Vector2Int.right : Vector2Int.up;
            int dist = axis == LineAxis.X ? d.x : d.y;
            int sign = dist >= 0 ? 1 : -1;
            float k = Mathf.Max(1f, axis == LineAxis.X ? step.x : step.y);
            int n = Mathf.FloorToInt(Mathf.Abs(dist) / k + 1e-4f);

            var steps = new List<LineStep>();
            for (int i = includeStart ? 0 : 1; i <= n; i++)
            {
                float t = sign * i * k;
                int whole = Mathf.FloorToInt(t + 0.5f);
                steps.Add(new LineStep { cell = start + dir * whole, remainder = (Vector2)dir * (t - whole) });
            }
            return (axis, steps);
        }

        public static Vector3 CellDeltaToWorld(Vector2 cells, float cw, float ch) =>
            new((cells.x - cells.y) * cw * 0.5f, (cells.x + cells.y) * ch * 0.5f, 0f);

        public static int ManualDelta(int actualOrder, int computedAtStart) => actualOrder - computedAtStart;

        public static int SortingFor(int computedAtCell, int manualDelta) => computedAtCell + manualDelta;

        public static Vector2 ExtraOffset(Vector3 actualStart, Vector3 standardStart, float mapScale)
        {
            var delta = actualStart - standardStart;
            return new Vector2(delta.x, delta.y) / Mathf.Max(0.0001f, mapScale);
        }

        public static float SuggestStep(float spriteWidth, float cellWidth, EdgeType edge)
        {
            bool edgeBlock = edge is EdgeType.LeftEdge or EdgeType.RightEdge or EdgeType.Corner;
            float unit = Mathf.Max(0.0001f, edgeBlock ? cellWidth * 0.5f : cellWidth);
            return Mathf.Max(1f, Mathf.Round(spriteWidth / unit * 10f) / 10f);
        }
    }
}
#endif
