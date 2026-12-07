using System;
using UnityEngine;

namespace HeroTower.Hero
{
    // Đếm thời gian đứng idle liên tục; đủ một khoảng ngẫu nhiên thì báo chạy idle phụ. Rời idle = đếm lại.
    public sealed class IdleVariantScheduler
    {
        private readonly Func<float, float, float> _randomRange;
        private Vector2 _interval;
        private float _elapsed;
        private float _wait = -1f;

        public IdleVariantScheduler(Func<float, float, float> randomRange)
        {
            _randomRange = randomRange;
        }

        public string Variant { get; private set; }

        public void Configure(string variant, Vector2 interval)
        {
            Variant = string.IsNullOrEmpty(variant) ? null : variant;
            _interval = new Vector2(Mathf.Max(0f, Mathf.Min(interval.x, interval.y)), Mathf.Max(0f, Mathf.Max(interval.x, interval.y)));
            Reset();
        }

        public bool Tick(float deltaTime, bool isIdle)
        {
            if (Variant == null || !isIdle)
            {
                Reset();
                return false;
            }

            if (_wait < 0f) _wait = _randomRange(_interval.x, _interval.y);
            _elapsed += deltaTime;
            if (_elapsed < _wait) return false;

            Reset();
            return true;
        }

        private void Reset()
        {
            _elapsed = 0f;
            _wait = -1f;
        }
    }
}
