using DG.Tweening;
using UnityEngine;

namespace HeroTower
{
    public class EnableScaleEffect : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 1f)]
        private float minScaleMultiplier = 0.85f;

        [SerializeField, Min(0.05f)]
        private float halfDuration = 0.75f;

        private Transform _target;
        private Vector3 _baseScale;
        private Tween _scaleTween;

        private void Awake()
        {
            _target = transform;
            _baseScale = _target.localScale;
        }

        private void OnEnable()
        {
            _scaleTween?.Kill();

            _target.localScale = _baseScale;

            _scaleTween = _target
                .DOScale(_baseScale * minScaleMultiplier, halfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void OnDisable()
        {
            _scaleTween?.Kill();
            _scaleTween = null;

            _target.localScale = _baseScale;
        }
    }
}