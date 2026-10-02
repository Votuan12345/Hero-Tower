using UnityEngine;

namespace HeroTower.Relic
{
    public static class RelicMath
    {
        /// <summary>0.5 làm tròn xa 0 (2.5 → 3, −2.5 → −3) theo rule GDD.</summary>
        public static int RoundHalfUp(float value)
        {
            var rounded = Mathf.FloorToInt(Mathf.Abs(value) + 0.5f);
            return value < 0f ? -rounded : rounded;
        }

        public static int Scale(int value, float multiplier) => RoundHalfUp(value * multiplier);
    }
}
