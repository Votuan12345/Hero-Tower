using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace HeroTower.Map
{
    public class HintPathVisualizer : MonoBehaviour
    {
        [Header("Arrow")]
        [SerializeField] private GameObject arrowPrefab;
        [SerializeField] private float arrowYOffset = 0.25f;
        
        private float _arrowSpacing;
        private int   _minArrows;
        private int   _maxArrows;
        private float _flowSpeed;
        private float _arrowScale;

        private class PathSegment
        {
            public Vector3[] Points;
            public float[] CumulativeLengths;
            public float TotalLength;
            public readonly List<Transform> Arrows = new();
            public readonly List<float> ArrowOffsets = new();
        }

        private readonly List<PathSegment> _segments = new();
        private bool _isPlaying;

        // ─── Public API ──────────────────────────────────────────────────────────

        public void Setup(
            float arrowSpacing, int minArrows, int maxArrows,
            float flowSpeed,    float arrowScale)
        {
            _arrowSpacing = arrowSpacing;
            _minArrows    = minArrows;
            _maxArrows    = maxArrows;
            _flowSpeed    = flowSpeed;
            _arrowScale   = arrowScale;
        }

        public void ShowPath(List<Vector3[]> pathSegments)
        {
            HidePath();
            if (pathSegments == null || pathSegments.Count == 0) return;

            foreach (var points in pathSegments)
            {
                if (points == null || points.Length < 2) continue;

                var segment = new PathSegment { Points = points };
                BuildCumulativeLengths(segment);
                if (segment.TotalLength < 0.001f) continue;

                int arrowCount = Mathf.Clamp(
                    Mathf.RoundToInt(segment.TotalLength / _arrowSpacing),
                    _minArrows, _maxArrows);

                SpawnArrows(segment, arrowCount);
                _segments.Add(segment);
            }

            _isPlaying = _segments.Count > 0;
        }
        
        public void HidePath()
        {
            _isPlaying = false;

            foreach (var segment in _segments)
            foreach (var arrow in segment.Arrows)
                if (arrow != null) Destroy(arrow.gameObject);

            _segments.Clear();
        }

        // ─── Update ──────────────────────────────────────────────────────────────

        private void Update()
        {
            if (!_isPlaying || _segments.Count == 0) return;

            float delta = _flowSpeed * Time.deltaTime;

            foreach (var segment in _segments)
            {
                for (int i = 0; i < segment.Arrows.Count; i++)
                {
                    if (segment.Arrows[i] == null) continue;

                    segment.ArrowOffsets[i] = (segment.ArrowOffsets[i] + delta) % 1f;

                    SamplePath(segment, segment.ArrowOffsets[i], out Vector3 pos, out Vector3 dir);

                    segment.Arrows[i].position = pos + Vector3.up * arrowYOffset;

                    if (dir != Vector3.zero)
                        segment.Arrows[i].rotation = Quaternion.LookRotation(Vector3.forward, dir);
                }
            }
        }
        // ─── Spawn ───────────────────────────────────────────────────────────────

        private void SpawnArrows(PathSegment segment, int count)
        {
            float spacing = 1f / count;

            for (int i = 0; i < count; i++)
            {
                float t = i * spacing;
                SamplePath(segment, t, out Vector3 pos, out Vector3 dir);

                var go = Instantiate(arrowPrefab, pos + Vector3.up * arrowYOffset,
                    dir != Vector3.zero
                        ? Quaternion.LookRotation(Vector3.forward, dir)
                        : Quaternion.identity,
                    transform);

                go.transform.localScale = Vector3.one * _arrowScale;

                segment.Arrows.Add(go.transform);
                segment.ArrowOffsets.Add(t);
            }
        }

        // ─── Path Sampling ───────────────────────────────────────────────────────

        private static void BuildCumulativeLengths(PathSegment segment)
        {
            var points = segment.Points;
            segment.CumulativeLengths = new float[points.Length];
            segment.CumulativeLengths[0] = 0f;

            for (int i = 1; i < points.Length; i++)
                segment.CumulativeLengths[i] = segment.CumulativeLengths[i - 1] +
                                               Vector3.Distance(points[i - 1], points[i]);

            segment.TotalLength = segment.CumulativeLengths[^1];
        }

        private static void SamplePath(PathSegment segment, float t, out Vector3 position, out Vector3 direction)
        {
            var points = segment.Points;
            var cumulative = segment.CumulativeLengths;
            float targetDist = Mathf.Clamp01(t) * segment.TotalLength;

            for (int i = 1; i < points.Length; i++)
            {
                if (cumulative[i] < targetDist && i < points.Length - 1)
                    continue;

                float segStart = cumulative[i - 1];
                float segEnd = cumulative[i];
                float segLen = segEnd - segStart;

                if (segLen < 0.0001f)
                {
                    position = points[i];
                    direction = Vector3.up;
                    return;
                }

                float localT = (targetDist - segStart) / segLen;
                position = Vector3.Lerp(points[i - 1], points[i], localT);
                direction = (points[i] - points[i - 1]).normalized;
                return;
            }

            position = points[^1];
            direction = (points[^1] - points[^2]).normalized;
        }

        private void OnDestroy() => HidePath();
    }
}
