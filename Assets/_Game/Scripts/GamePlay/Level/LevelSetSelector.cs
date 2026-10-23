using System;

namespace HeroTower.Level
{
    public enum LevelSet
    {
        Normal,
        TapJoy,
    }

    public static class LevelSetSelector
    {
        public const string NormalValue = "normal";
        public const string TapJoyValue = "tapjoy";

        public static LevelSet Parse(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return LevelSet.Normal;

            return string.Equals(raw.Trim(), TapJoyValue, StringComparison.OrdinalIgnoreCase)
                ? LevelSet.TapJoy
                : LevelSet.Normal;
        }

        public static bool IsValid(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            string value = raw.Trim();
            return string.Equals(value, NormalValue, StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, TapJoyValue, StringComparison.OrdinalIgnoreCase);
        }

        public static string ToStoredValue(LevelSet set)
        {
            return set == LevelSet.TapJoy ? TapJoyValue : NormalValue;
        }

        // Switch sets only on a new level or the first level of the session, never on restart / revive.
        public static bool ShouldApplyAtCheckpoint(int lastLoadedProgressId, int progressId)
        {
            return lastLoadedProgressId < 0 || lastLoadedProgressId != progressId;
        }

        // Set to use for the level being loaded. A QA override applies on any load (restart too);
        // forceApply = the override was just cleared, so return to the Remote value on any load as well.
        public static LevelSet ResolveCheckpoint(LevelSet active, LevelSet remote, LevelSet? qaOverride, bool forceApply, int lastLoadedProgressId, int progressId)
        {
            if (qaOverride.HasValue)
                return qaOverride.Value;

            if (forceApply || ShouldApplyAtCheckpoint(lastLoadedProgressId, progressId))
                return remote;

            return active;
        }
    }
}
