using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace HeroTower.Map
{
    public class HintPathVisualizer : MonoBehaviour
    {
        [Header("Arrow")]
        [SerializeField] private GameObject arrowPrefab;
        [SerializeField] private float arrowYOffset = 0.1f;
        
        private float _arrowSpacing;
        private int   _minArrows;
        private int   _maxArrows;
        private float _flowSpeed;
        private float _arrowScale;

        // Path data
        private Vector3[] _pathPoints;
        private float[]   _cumulativeLengths; 
        private float     _totalLength;

        // Arrows
        private readonly List<Transform> _arrows    = new();
        private readonly List<float>     _arrowOffsets = new();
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

        public void ShowPath(Vector3[] pathPoints)
        {
            HidePath();

            if (pathPoints == null || pathPoints.Length < 2) return;

            _pathPoints = pathPoints;
            BuildCumulativeLengths();

            if (_totalLength < 0.001f) return;

            int arrowCount = Mathf.Clamp(
                Mathf.RoundToInt(_totalLength / _arrowSpacing),
                _minArrows,
                _maxArrows);

            SpawnArrows(arrowCount);
            _isPlaying = true;
        }

        public void HidePath()
        {
            _isPlaying = false;

            foreach (var arrow in _arrows)
                if (arrow != null) Destroy(arrow.gameObject);

            _arrows.Clear();
            _arrowOffsets.Clear();
            _pathPoints = null;
        }

        // ─── Update ──────────────────────────────────────────────────────────────

        private void Update()
        {
            if (!_isPlaying || _arrows.Count == 0 || _pathPoints == null) return;

            float delta = _flowSpeed * Time.deltaTime;

            for (int i = 0; i < _arrows.Count; i++)
            {
                if (_arrows[i] == null) continue;

                _arrowOffsets[i] = (_arrowOffsets[i] + delta) % 1f;

                SamplePath(_arrowOffsets[i], out Vector3 pos, out Vector3 dir);

                _arrows[i].position = pos + Vector3.up * arrowYOffset;

                if (dir != Vector3.zero)
                    _arrows[i].rotation = Quaternion.LookRotation(Vector3.forward, dir);
            }
        }

        // ─── Spawn ───────────────────────────────────────────────────────────────

        private void SpawnArrows(int count)
        {
            float spacing = 1f / count;

            for (int i = 0; i < count; i++)
            {
                float t = i * spacing;

                SamplePath(t, out Vector3 pos, out Vector3 dir);

                var go = Instantiate(arrowPrefab, pos + Vector3.up * arrowYOffset,
                    dir != Vector3.zero
                        ? Quaternion.LookRotation(Vector3.forward, dir)
                        : Quaternion.identity,
                    transform);

                go.transform.localScale = Vector3.one * _arrowScale;

                // // Fade in
                // var sr = go.GetComponent<SpriteRenderer>();
                // if (sr != null)
                // {
                //     sr.color = new Color(1, 1, 1, 0);
                //     sr.DOFade(1f, 0.3f).SetDelay(i * 0.05f);
                // }

                _arrows.Add(go.transform);
                _arrowOffsets.Add(t);
            }
        }

        // ─── Path Sampling ───────────────────────────────────────────────────────

        private void BuildCumulativeLengths()
        {
            _cumulativeLengths    = new float[_pathPoints.Length];
            _cumulativeLengths[0] = 0f;

            for (int i = 1; i < _pathPoints.Length; i++)
                _cumulativeLengths[i] = _cumulativeLengths[i - 1] +
                    Vector3.Distance(_pathPoints[i - 1], _pathPoints[i]);

            _totalLength = _cumulativeLengths[^1];
        }

        /// <summary>
        /// Sample position + direction tại t (0→1) dọc path.
        /// </summary>
        private void SamplePath(float t, out Vector3 position, out Vector3 direction)
        {
            float targetDist = Mathf.Clamp01(t) * _totalLength;

            for (int i = 1; i < _pathPoints.Length; i++)
            {
                if (_cumulativeLengths[i] < targetDist && i < _pathPoints.Length - 1)
                    continue;

                float segStart = _cumulativeLengths[i - 1];
                float segEnd   = _cumulativeLengths[i];
                float segLen   = segEnd - segStart;

                if (segLen < 0.0001f)
                {
                    position  = _pathPoints[i];
                    direction = Vector3.up;
                    return;
                }

                float localT = (targetDist - segStart) / segLen;
                position  = Vector3.Lerp(_pathPoints[i - 1], _pathPoints[i], localT);
                direction = (_pathPoints[i] - _pathPoints[i - 1]).normalized;
                return;
            }

            position  = _pathPoints[^1];
            direction = (_pathPoints[^1] - _pathPoints[^2]).normalized;
        }

        // ─── Lifecycle ───────────────────────────────────────────────────────────

        private void OnDestroy() => HidePath();
    }
}
