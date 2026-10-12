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

        // MKT rule: campaign contains "TJ" (case-sensitive, same as the RC condition SEGMENT_TJ_ADS_ON).
        public const string TapJoyCampaignMarker = "TJ";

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

        // Checked on the Campaign_Name value (36-char cut) so the level set and the RC ads condition see the same string.
        public static bool IsTapJoyCampaign(string campaign)
        {
            string value = AdsSegmentService.ToUserPropertyValue(campaign);
            return value.IndexOf(TapJoyCampaignMarker, StringComparison.Ordinal) >= 0;
        }

        // Lock right after AppsFlyer attribution, no Remote Config: TJ campaign → TapJoy, anything else (other / organic) → Normal.
        public static bool TryResolve(bool attributionDone, string campaign, out LevelSet set)
        {
            set = LevelSet.Normal;
            if (!attributionDone)
                return false;

            if (IsTapJoyCampaign(campaign))
                set = LevelSet.TapJoy;
            return true;
        }

        // Switch sets only on a new level or the first level of the session, never on restart / revive.
        public static bool ShouldApplyAtCheckpoint(int lastLoadedProgressId, int progressId)
        {
            return lastLoadedProgressId < 0 || lastLoadedProgressId != progressId;
        }

        // Set to use for the level being loaded. A QA override applies on any load (restart too);
        // forceApply = the override was just cleared, so return to the real lock on any load as well.
        public static LevelSet ResolveCheckpoint(LevelSet active, LevelSet? locked, LevelSet? qaOverride, bool forceApply, int lastLoadedProgressId, int progressId)
        {
            if (qaOverride.HasValue)
                return qaOverride.Value;

            if (forceApply || ShouldApplyAtCheckpoint(lastLoadedProgressId, progressId))
                return locked ?? LevelSet.Normal;

            return active;
        }
    }
}
