using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace HeroTower.Map
{
    public class PathVisualizer : MonoBehaviour
    {
        [Header("Dot Settings")]
        [SerializeField] private GameObject dotPrefab;
        [SerializeField] private float dotSpacing   = 0.35f;
        [SerializeField] private float dotYOffset   = 0.05f;
        [SerializeField] private int   maxDots      = 40;
        [SerializeField] private float dotBaseScale = 0.18f;

        [Header("Animation")]
        [SerializeField] private float fadeInDuration = 0.15f;
        [SerializeField] private float pulseDuration  = 0.6f;
        [SerializeField] private float pulseScaleMax  = 1.15f;

        private ObjectPool<Transform> _pool;
        
        private readonly List<Transform> _activeDots = new(64);
        
        private static readonly List<Vector3> _sampleBuffer = new(64);

        // ─────────────────────────────────────────────────────────────────────

        private void Awake()
        {
            _pool = new ObjectPool<Transform>(
                prefab: dotPrefab.transform,
                parent: transform,
                prewarm: Mathf.Min(maxDots, 20),
                onRelease: dot =>
                {
                    DOTween.Kill(dot);
                    dot.localScale = Vector3.one * dotBaseScale;
                },
                maxSize: maxDots
            );
        }

        private void OnDestroy()
        {
            HidePath();
        }

        // ─────────────────────────────────────────────────────────────────────
        // PUBLIC
        // ─────────────────────────────────────────────────────────────────────

        public void ShowPath(Vector3[] pathPoints)
        {
            if (pathPoints == null || pathPoints.Length < 2)
            {
                HidePath();
                return;
            }

            var positions = SamplePathBySpacing(pathPoints, dotSpacing);

            int requiredDots = Mathf.Min(positions.Count, maxDots);

            EnsureDotCount(requiredDots);

            for (int i = 0; i < requiredDots; i++)
            {
                Transform dot = _activeDots[i];

                dot.position = positions[i] + Vector3.up * dotYOffset;
            }
        }

        public void HidePath()
        {
            for (int i = 0; i < _activeDots.Count; i++)
            {
                _pool.Release(_activeDots[i]);
            }

            _activeDots.Clear();
        }

        // ─────────────────────────────────────────────────────────────────────
        // DOT MANAGEMENT
        // ─────────────────────────────────────────────────────────────────────

        private void EnsureDotCount(int required)
        {
            while (_activeDots.Count < required)
            {
                Transform dot = _pool.Get();

                dot.localScale = Vector3.zero;

                DOTween.Kill(dot);
                
                dot.DOScale(dotBaseScale, fadeInDuration)
                   .SetEase(Ease.OutBack);
                
                float delay = _activeDots.Count * 0.04f;

                dot.DOScale(dotBaseScale * pulseScaleMax, pulseDuration)
                   .SetEase(Ease.InOutSine)
                   .SetLoops(-1, LoopType.Yoyo)
                   .SetDelay(delay);

                _activeDots.Add(dot);
            }
            
            while (_activeDots.Count > required)
            {
                int lastIndex = _activeDots.Count - 1;

                Transform dot = _activeDots[lastIndex];

                _pool.Release(dot);

                _activeDots.RemoveAt(lastIndex);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // PATH SAMPLING
        // ─────────────────────────────────────────────────────────────────────
        
        private static List<Vector3> SamplePathBySpacing(Vector3[] path, float spacing)
        {
            _sampleBuffer.Clear();

            float nextDistance = spacing * 0.5f;
            float distanceSoFar = 0f;

            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector3 start = path[i];
                Vector3 end   = path[i + 1];

                Vector3 segment = end - start;

                float segLength = segment.magnitude;

                if (segLength <= 0.001f)
                    continue;

                while (nextDistance <= distanceSoFar + segLength)
                {
                    float t = (nextDistance - distanceSoFar) / segLength;
                    
                    if (i == path.Length - 2 && t > 0.95f)
                        break;

                    _sampleBuffer.Add(start + segment * t);

                    if (_sampleBuffer.Count >= 40)
                        return _sampleBuffer;

                    nextDistance += spacing;
                }

                distanceSoFar += segLength;
            }

            return _sampleBuffer;
        }
    }
}