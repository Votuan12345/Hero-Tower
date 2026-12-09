using UnityEngine;

namespace HeroTower.Hero
{
    public static class PumpkinDropTimeline
    {
        public static float LandTime(float appearDuration, float appearTimeScale, float hold, float fall) =>
            appearDuration / Mathf.Max(appearTimeScale, 0.01f) + hold + fall;

        public static float ImpactTime(float appearDuration, float appearTimeScale, float hold, float fall, float impactDelay) =>
            LandTime(appearDuration, appearTimeScale, hold, fall) + impactDelay;
    }
}
