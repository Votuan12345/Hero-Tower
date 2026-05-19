using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace HeroTower.Map
{
    public class PathVisualizer : MonoBehaviour
    {
        [Header("Dot Settings")]
        [SerializeField] private GameObject dotPrefab;
        [SerializeField] private float dotSpacing = 0.55f;
        [SerializeField] private float dotYOffset = 0.05f;
        [SerializeField] private int maxDots = 40;
        [SerializeField] private float dotBaseScale = 0.18f;

        [Header("Animation")]
        [SerializeField] private float fadeInDuration = 0.15f;
        [SerializeField] private float pulseDuration = 0.6f;
        [SerializeField] private float pulseScaleMax = 1.15f;
        [SerializeField] private float fadeOutDuration = 0.15f;
        [SerializeField] private float dotAppearDelayStep = 0.03f;

        [Header("Pass Detection")]
        [SerializeField] private float closeThreshold = 0.25f;

        private ObjectPool<Transform> _pool;

        private readonly List<Transform> _activeDots = new(64);
        private readonly List<bool> _fadedOut = new(64);
        private readonly List<Vector3> _sampleBuffer = new(64);
        private readonly List<float> _dotDistances = new(64);
        
        private Vector3[] _currentPathPoints;
        private float[] _cumulativeLengths;
        private float _totalPathLength;
        
        private float _closeThresholdSqr;

        // ─── Lifecycle ───────────────────────────────────────────────────────────

        private void Awake()
        {
            if (dotPrefab == null)
            {
                GameLogger.LogError($"{nameof(PathVisualizer)} missing dotPrefab.");
                enabled = false;
                return;
            }

            _closeThresholdSqr = closeThreshold * closeThreshold;

            _pool = new ObjectPool<Transform>(
                prefab: dotPrefab.transform,
                parent: transform,
                prewarm: Mathf.Min(maxDots, 20),
                onRelease: ResetDotOnRelease,
                maxSize: maxDots
            );
        }

        private void OnDestroy()
        {
            HidePath();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            dotSpacing = Mathf.Max(0.01f, dotSpacing);
            maxDots = Mathf.Max(0, maxDots);
            dotBaseScale = Mathf.Max(0f, dotBaseScale);

            fadeInDuration = Mathf.Max(0f, fadeInDuration);
            pulseDuration = Mathf.Max(0.01f, pulseDuration);
            pulseScaleMax = Mathf.Max(1f, pulseScaleMax);
            fadeOutDuration = Mathf.Max(0f, fadeOutDuration);
            dotAppearDelayStep = Mathf.Max(0f, dotAppearDelayStep);

            closeThreshold = Mathf.Max(0.001f, closeThreshold);
            _closeThresholdSqr = closeThreshold * closeThreshold;
        }
#endif

        // ─── Public API ──────────────────────────────────────────────────────────

        public void ShowPath(Vector3[] pathPoints)
        {
            if (pathPoints == null || pathPoints.Length < 2 || maxDots <= 0)
            {
                HidePath();
                return;
            }
    
            _currentPathPoints = (Vector3[])pathPoints.Clone();
            BuildCumulativeLengths(_currentPathPoints);

            if (_totalPathLength <= 0.001f)
            {
                HidePath();
                return;
            }

            List<Vector3> positions = SamplePathBySpacing(_currentPathPoints, dotSpacing, maxDots);
            int requiredDots = Mathf.Min(positions.Count, maxDots);
    
            if (requiredDots <= 0)
            {
                HidePath();
                return;
            }

            EnsureDotCount(requiredDots);
            _dotDistances.Clear();
    
            for (int i = 0; i < requiredDots; i++)
            {
                Transform dot = _activeDots[i];

                DOTween.Kill(dot);

                Vector3 dotPosition = positions[i];

                dot.position = dotPosition + Vector3.up * dotYOffset;
                dot.localScale = Vector3.zero;
                dot.gameObject.SetActive(true);

                _fadedOut[i] = false;
        
                float distanceOnPath = GetClosestDistanceOnPath(dotPosition);
                _dotDistances.Add(distanceOnPath);
        
                PlayDotAppear(dot, i);
            }
        }

        public void HidePath()
        {
            if (_pool == null)
                return;

            for (int i = 0; i < _activeDots.Count; i++)
            {
                Transform dot = _activeDots[i];

                if (dot == null)
                    continue;

                DOTween.Kill(dot);
                _pool.Release(dot);
            }

            _activeDots.Clear();
            _fadedOut.Clear();
            _dotDistances.Clear();

            _currentPathPoints = null;
            _cumulativeLengths = null;
            _totalPathLength = 0f;
        }
        
        public void UpdateDotsByPlayerPosition(Vector3 playerPos)
        {
            if (_activeDots.Count == 0)
                return;

            if (_currentPathPoints == null || _currentPathPoints.Length < 2)
                return;

            if (_dotDistances.Count == 0)
                return;

            float playerProgress = GetClosestDistanceOnPath(playerPos);
            float passPadding = closeThreshold;

            for (int i = _activeDots.Count - 1; i >= 0; i--)
            {
                if (i >= _activeDots.Count)
                    continue;

                if (i >= _fadedOut.Count)
                    continue;

                if (i >= _dotDistances.Count)
                    continue;

                if (_fadedOut[i])
                    continue;

                Transform dot = _activeDots[i];

                if (dot == null)
                    continue;

                if (_dotDistances[i] <= playerProgress + passPadding)
                    FadeOutDot(i);
            }
        }

        // ─── Direction ───────────────────────────────────────────────────────────
        
        private float GetClosestDistanceOnPath(Vector3 worldPos)
        {
            if (_currentPathPoints == null || _currentPathPoints.Length < 2)
                return 0f;

            if (_cumulativeLengths == null || _cumulativeLengths.Length != _currentPathPoints.Length)
                return 0f;

            float bestSqrDistance = float.MaxValue;
            float bestDistanceOnPath = 0f;

            for (int i = 0; i < _currentPathPoints.Length - 1; i++)
            {
                Vector3 a = _currentPathPoints[i];
                Vector3 b = _currentPathPoints[i + 1];

                Vector3 ab = b - a;
                float abSqr = ab.sqrMagnitude;

                if (abSqr <= 0.0001f)
                    continue;

                float t = Vector3.Dot(worldPos - a, ab) / abSqr;
                t = Mathf.Clamp01(t);

                Vector3 closestPoint = a + ab * t;
                float sqrDistance = (worldPos - closestPoint).sqrMagnitude;

                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;

                    float segmentLength = Mathf.Sqrt(abSqr);
                    bestDistanceOnPath = _cumulativeLengths[i] + segmentLength * t;
                }
            }

            return bestDistanceOnPath;
        }
        
        private void BuildCumulativeLengths(Vector3[] path)
        {
            _cumulativeLengths = new float[path.Length];
            _cumulativeLengths[0] = 0f;

            for (int i = 1; i < path.Length; i++)
            {
                _cumulativeLengths[i] =
                    _cumulativeLengths[i - 1] +
                    Vector3.Distance(path[i - 1], path[i]);
            }

            _totalPathLength = _cumulativeLengths[^1];
        }

        // ─── Animation ───────────────────────────────────────────────────────────

        private void PlayDotAppear(Transform dot, int index)
        {
            float delay = index * dotAppearDelayStep;

            dot.DOScale(dotBaseScale, fadeInDuration)
               .SetDelay(delay)
               .SetEase(Ease.OutBack)
               .OnComplete(() =>
               {
                   if (dot == null)
                       return;

                   StartDotPulse(dot);
               });
        }

        private void StartDotPulse(Transform dot)
        {
            DOTween.Kill(dot);

            dot.localScale = Vector3.one * dotBaseScale;

            dot.DOScale(dotBaseScale * pulseScaleMax, pulseDuration)
               .SetEase(Ease.InOutSine)
               .SetLoops(-1, LoopType.Yoyo);
        }

        private void FadeOutDot(int index)
        {
            if (index < 0 || index >= _activeDots.Count)
                return;

            if (_fadedOut[index])
                return;

            _fadedOut[index] = true;

            Transform dot = _activeDots[index];

            if (dot == null)
                return;

            DOTween.Kill(dot);

            dot.DOScale(0f, fadeOutDuration)
               .SetEase(Ease.InBack)
               .OnComplete(() => ReleaseDotIfStillActive(dot));
        }

        private void ReleaseDotIfStillActive(Transform dot)
        {
            if (dot == null)
                return;

            int index = _activeDots.IndexOf(dot);

            if (index < 0)
                return;

            DOTween.Kill(dot);

            _pool.Release(dot);

            _activeDots.RemoveAt(index);
            if (index < _fadedOut.Count)
                _fadedOut.RemoveAt(index);

            if (index < _dotDistances.Count)
                _dotDistances.RemoveAt(index);
        }

        // ─── Dot Management ──────────────────────────────────────────────────────

        private void EnsureDotCount(int required)
        {
            required = Mathf.Clamp(required, 0, maxDots);

            while (_activeDots.Count < required)
            {
                Transform dot = _pool.Get();

                DOTween.Kill(dot);

                dot.localScale = Vector3.zero;

                _activeDots.Add(dot);
                _fadedOut.Add(false);
            }

            while (_activeDots.Count > required)
            {
                int last = _activeDots.Count - 1;
                Transform dot = _activeDots[last];

                if (dot != null)
                {
                    DOTween.Kill(dot);
                    _pool.Release(dot);
                }

                _activeDots.RemoveAt(last);

                if (last < _fadedOut.Count)
                    _fadedOut.RemoveAt(last);

                if (last < _dotDistances.Count)
                    _dotDistances.RemoveAt(last);
            }
        }

        private void ResetDotOnRelease(Transform dot)
        {
            if (dot == null)
                return;

            DOTween.Kill(dot);

            dot.localScale = Vector3.one * dotBaseScale;
        }

        // ─── Path Sampling ───────────────────────────────────────────────────────

        private List<Vector3> SamplePathBySpacing(Vector3[] path, float spacing, int maxCount)
        {
            _sampleBuffer.Clear();

            if (path == null || path.Length < 2 || maxCount <= 0)
                return _sampleBuffer;

            spacing = Mathf.Max(0.01f, spacing);

            float nextDistance = spacing * 0.5f;
            float distanceSoFar = 0f;

            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector3 start = path[i];
                Vector3 end = path[i + 1];
                Vector3 segment = end - start;

                float segmentLength = segment.magnitude;

                if (segmentLength <= 0.001f)
                    continue;

                while (nextDistance <= distanceSoFar + segmentLength)
                {
                    float t = (nextDistance - distanceSoFar) / segmentLength;
                    
                    if (i == path.Length - 2 && t > 0.95f)
                        break;

                    _sampleBuffer.Add(start + segment * t);

                    if (_sampleBuffer.Count >= maxCount)
                        return _sampleBuffer;

                    nextDistance += spacing;
                }

                distanceSoFar += segmentLength;
            }

            return _sampleBuffer;
        }
    }
}