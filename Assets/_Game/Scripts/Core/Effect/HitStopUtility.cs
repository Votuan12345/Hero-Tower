using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace HeroTower.Core
{
    public static class HitStopUtility
    {
        public const float DefaultDuration = 0.08f;

        public static async UniTask PlayAsync(float duration, CancellationToken ct, params Action<float>[] setTimeScaleActions)
        {
            if (duration <= 0f || setTimeScaleActions == null || setTimeScaleActions.Length == 0)
                return;

            foreach (var action in setTimeScaleActions)
                action?.Invoke(0f);
            
            GameLogger.Log($"[HitStopUtility] HitStop duration: {duration}s");
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(duration), ignoreTimeScale: true, cancellationToken: ct);
            }
            finally
            {
                foreach (var action in setTimeScaleActions)
                    action?.Invoke(1f);
            }
        }
    }
}