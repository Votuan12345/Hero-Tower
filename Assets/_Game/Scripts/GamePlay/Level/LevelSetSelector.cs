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
        public const string RemoteKey = "level_set";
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

        // No campaign (organic): Normal right after attribution, no RC needed.
        // Campaign: wait for an RC value fetched with Campaign_Name set; anything but "tapjoy" is Normal.
        public static bool TryResolve(bool attributionDone, bool hasCampaign, bool freshRemoteReceived, string freshRemoteRaw, out LevelSet set)
        {
            set = LevelSet.Normal;
            if (!attributionDone)
                return false;

            if (!hasCampaign)
                return true;

            if (!freshRemoteReceived)
                return false;

            set = Parse(freshRemoteRaw);
            return true;
        }

        // A fetch is fresh when Campaign_Name was already set (saved campaign) or attribution was known when it started.
        public static bool IsRemoteFresh(bool campaignPropertySetAtFetchStart, bool attributionDoneAtFetchStart)
        {
            return campaignPropertySetAtFetchStart || attributionDoneAtFetchStart;
        }

        // A fetch can finish without throwing yet fail (offline, throttled): values are the old active ones, never lock on them.
        public static bool IsFetchUsableForLock(bool fresh, bool fetchSucceeded)
        {
            return fresh && fetchSucceeded;
        }

        // Switch sets only on a new level or the first level of the session, never on restart / revive.
        public static bool ShouldApplyAtCheckpoint(int lastLoadedProgressId, int progressId)
        {
            return lastLoadedProgressId < 0 || lastLoadedProgressId != progressId;
        }
    }
}
