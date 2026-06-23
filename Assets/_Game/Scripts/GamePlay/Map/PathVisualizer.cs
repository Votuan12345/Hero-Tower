using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace HeroTower.Map
{
    public class PathVisualizer : MonoBehaviour
    {
        [Header("Dot Settings")]
        [SerializeField] private GameObject dotPrefab;
        [SerializeField] private float dotSpacing = 1.3f;
        [SerializeField] private float dotYOffset = 0.05f;
        [SerializeField] private int maxDots = 50;
        [SerializeField] private float dotBaseScale = 0.5f;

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
        private readonly List<float> _dotDistances = new(64);
        
        private Vector3[] _currentPathPoints;
        private float[] _cumulativeLengths;
        private float _totalPathLength;
        private float _visiblePathEndDistance;
        private float _nextDotDistance;
        private float _lastPlayerProgress;
        private bool _hasPlayerProgress;
        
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
            HidePath();

            if (pathPoints == null || pathPoints.Length < 2 || maxDots <= 0)
            {
                return;
            }
    
            _currentPathPoints = (Vector3[])pathPoints.Clone();
            BuildCumulativeLengths(_currentPathPoints);

            if (_totalPathLength <= 0.001f)
            {
                HidePath();
                return;
            }

            _nextDotDistance = Mathf.Max(0.01f, dotSpacing) * 0.5f;
            _lastPlayerProgress = 0f;
            _hasPlayerProgress = false;

            SpawnInitialDots();

            if (_activeDots.Count <= 0)
                HidePath();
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
            _visiblePathEndDistance = 0f;
            _nextDotDistance = 0f;
            _lastPlayerProgress = 0f;
            _hasPlayerProgress = false;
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
            _lastPlayerProgress = playerProgress;
            _hasPlayerProgress = true;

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
            _visiblePathEndDistance = _totalPathLength;

            if (path.Length >= 2)
            {
                float finalSegmentLength = Vector3.Distance(path[^2], path[^1]);
                if (finalSegmentLength > 0.001f)
                    _visiblePathEndDistance = _cumulativeLengths[^2] + finalSegmentLength * 0.95f;
            }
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
               .OnComplete(() => RecycleOrReleaseDotIfStillActive(dot));
        }

        private void RecycleOrReleaseDotIfStillActive(Transform dot)
        {
            if (dot == null)
                return;

            int index = _activeDots.IndexOf(dot);

            if (index < 0)
                return;

            DOTween.Kill(dot);

            if (TryGetNextDotSample(out Vector3 nextPosition, out float nextDistance))
            {
                PrepareDot(dot, nextPosition, nextDistance, 0);
                return;
            }

            _pool.Release(dot);

            _activeDots.RemoveAt(index);
            if (index < _fadedOut.Count)
                _fadedOut.RemoveAt(index);

            if (index < _dotDistances.Count)
                _dotDistances.RemoveAt(index);
        }

        // ─── Dot Management ──────────────────────────────────────────────────────

        private void SpawnInitialDots()
        {
            int delayIndex = 0;

            while (_activeDots.Count < maxDots &&
                   TryGetNextDotSample(out Vector3 dotPosition, out float distanceOnPath))
            {
                Transform dot = _pool.Get();

                _activeDots.Add(dot);
                _fadedOut.Add(false);
                _dotDistances.Add(distanceOnPath);

                PrepareDot(dot, dotPosition, distanceOnPath, delayIndex);
                delayIndex++;
            }
        }

        private void PrepareDot(Transform dot, Vector3 dotPosition, float distanceOnPath, int delayIndex)
        {
            if (dot == null)
                return;

            DOTween.Kill(dot);

            dot.position = dotPosition + Vector3.up * dotYOffset;
            dot.localScale = Vector3.zero;
            dot.gameObject.SetActive(true);

            int index = _activeDots.IndexOf(dot);
            if (index >= 0)
            {
                _fadedOut[index] = false;

                if (index < _dotDistances.Count)
                    _dotDistances[index] = distanceOnPath;
                else
                    _dotDistances.Add(distanceOnPath);
            }

            PlayDotAppear(dot, delayIndex);
        }

        private void ResetDotOnRelease(Transform dot)
        {
            if (dot == null)
                return;

            DOTween.Kill(dot);

            dot.localScale = Vector3.one * dotBaseScale;
        }

        // ─── Path Sampling ───────────────────────────────────────────────────────

        private bool TryGetNextDotSample(out Vector3 position, out float distanceOnPath)
        {
            position = Vector3.zero;
            distanceOnPath = 0f;

            if (_currentPathPoints == null || _currentPathPoints.Length < 2)
                return false;

            if (_cumulativeLengths == null || _cumulativeLengths.Length != _currentPathPoints.Length)
                return false;

            float spacing = Mathf.Max(0.01f, dotSpacing);
            float minimumVisibleDistance = _hasPlayerProgress
                ? _lastPlayerProgress + closeThreshold
                : float.NegativeInfinity;

            while (_nextDotDistance <= _visiblePathEndDistance)
            {
                float candidateDistance = _nextDotDistance;
                _nextDotDistance += spacing;

                if (candidateDistance <= minimumVisibleDistance)
                    continue;

                if (!TrySamplePathAtDistance(candidateDistance, out position))
                    continue;

                distanceOnPath = candidateDistance;
                return true;
            }

            return false;
        }

        private bool TrySamplePathAtDistance(float distanceOnPath, out Vector3 position)
        {
            position = Vector3.zero;

            if (_currentPathPoints == null || _currentPathPoints.Length < 2)
                return false;

            float targetDistance = Mathf.Clamp(distanceOnPath, 0f, _totalPathLength);

            for (int i = 1; i < _currentPathPoints.Length; i++)
            {
                if (_cumulativeLengths[i] < targetDistance && i < _currentPathPoints.Length - 1)
                    continue;

                float segmentStart = _cumulativeLengths[i - 1];
                float segmentEnd = _cumulativeLengths[i];
                float segmentLength = segmentEnd - segmentStart;

                if (segmentLength < 0.0001f)
                    continue;

                float t = (targetDistance - segmentStart) / segmentLength;
                position = Vector3.Lerp(_currentPathPoints[i - 1], _currentPathPoints[i], t);
                return true;
            }

            position = _currentPathPoints[^1];
            return true;
        }
    }
}
