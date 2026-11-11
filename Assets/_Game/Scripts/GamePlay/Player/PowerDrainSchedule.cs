using UnityEngine;

namespace HeroTower.Player
{
    public static class PowerDrainSchedule
    {
        // Các đòn trước đòn cuối chia đều comboShare; đòn cuối luôn đưa về 0.
        public static float RemainingFraction(int hitsDone, int totalHits, float comboShare)
        {
            if (totalHits <= 0 || hitsDone >= totalHits) return 0f;
            if (hitsDone <= 0) return 1f;

            return 1f - Mathf.Clamp01(comboShare) * hitsDone / (totalHits - 1);
        }

        public static int Apply(int power, float fraction) =>
            Mathf.Max(0, Mathf.RoundToInt(power * Mathf.Clamp01(fraction)));
    }
}
