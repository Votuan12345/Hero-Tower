using System;

namespace HeroTower.Entities
{
    // Chưa Arm hoặc đã Stop thì không bao giờ báo phát. Stop giữ nguyên cho tới lần Arm sau (spawn mới).
    public sealed class PrincessScaredSfxSchedule
    {
        public const float MinAllowedInterval = 1f;

        private readonly Func<float, float, float> _randomRange;
        private float _minInterval;
        private float _maxInterval;
        private float _remaining;

        public bool IsActive { get; private set; }
        public float Remaining => _remaining;

        public PrincessScaredSfxSchedule(Func<float, float, float> randomRange)
        {
            _randomRange = randomRange ?? throw new ArgumentNullException(nameof(randomRange));
        }

        public void Arm(float minInterval, float maxInterval)
        {
            _minInterval = Sanitize(minInterval);
            _maxInterval = Math.Max(_minInterval, Sanitize(maxInterval));
            _remaining = NextInterval();
            IsActive = true;
        }

        public void Stop() => IsActive = false;

        // Mỗi tick phát tối đa 1 lần; sau khi phát đếm lại nguyên khoảng mới (frame giật dài không phát dồn).
        public bool Tick(float deltaTime, bool canPlay)
        {
            if (!IsActive || !canPlay || float.IsNaN(deltaTime) || deltaTime <= 0f)
                return false;

            _remaining -= deltaTime;
            if (_remaining > 0f)
                return false;

            _remaining = NextInterval();
            return true;
        }

        private float NextInterval()
        {
            var value = _randomRange(_minInterval, _maxInterval);
            if (float.IsNaN(value)) return _minInterval;
            return Math.Min(_maxInterval, Math.Max(_minInterval, value));
        }

        private static float Sanitize(float seconds) =>
            float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < MinAllowedInterval
                ? MinAllowedInterval
                : seconds;
    }
}
