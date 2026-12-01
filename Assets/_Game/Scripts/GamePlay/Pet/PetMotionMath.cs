using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Pet
{
    public static class PetStepClock
    {
        // Số mốc (giây trong 1 vòng anim lặp) nằm trong (prev, cur]; cur < prev nghĩa là anim đã quay vòng.
        public static int CountCrossed(float prevTime, float curTime, float duration, IReadOnlyList<float> times)
        {
            if (times == null || duration <= 0f) return 0;

            int count = 0;
            foreach (var t in times)
            {
                bool crossed = curTime >= prevTime
                    ? t > prevTime && t <= curTime
                    : t > prevTime && t <= duration || t >= 0f && t <= curTime;
                if (crossed) count++;
            }

            return count;
        }
    }

    public static class PetArc
    {
        public static Vector3 Evaluate(Vector3 from, Vector3 to, float height, float t)
        {
            var control = (from + to) * 0.5f + Vector3.up * height;
            float u = 1f - t;
            return u * u * from + 2f * u * t * control + t * t * to;
        }

        public static float FlightTime(float distance, float speed, float maxTime)
            => Mathf.Min(distance / Mathf.Max(0.01f, speed), maxTime);

        // Phần nhô lên của Evaluate so với đường thẳng from→to.
        public static float Lift(float height, float t) => 2f * t * (1f - t) * height;
    }

    public static class PetShadowMath
    {
        // 0 = ở độ cao bay thường (bóng đủ to / đậm), 1 = cao hơn từ fadeHeight trở lên (bóng nhỏ / nhạt nhất).
        public static float Fade(float heightAboveNormal, float fadeHeight)
            => fadeHeight <= 0f ? 0f : Mathf.Clamp01(heightAboveNormal / fadeHeight);
    }
}
