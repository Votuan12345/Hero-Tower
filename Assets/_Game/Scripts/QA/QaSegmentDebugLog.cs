#if QA_SEGMENT || UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// QA build only (QA_SEGMENT; Editor for tests): realtime TapJoy / AppsFlyer / RC state + ordered timeline
// shown by QaSegmentOverlay. Hooks that write here are all inside #if QA_SEGMENT.
public static class QaSegmentDebugLog
{
    public const int Capacity = 60;

    private static readonly List<string> _entries = new List<string>();
    private static readonly object _lock = new object();

    // Raw AppsFlyer conversion callback summary, or "FAIL: ..." / "INVALID payload".
    public static string AfCallback;
    // Value the game passed to FirebaseAnalytics.SetUserProperty(Campaign_Name) (after 36-char cut).
    public static string FirebaseCampaignName;
    // Last RC fetch status (RC now only drives ads config, not the level set).
    public static string RemoteFetchInfo;

    public static IReadOnlyList<string> Entries
    {
        get { lock (_lock) return _entries.ToArray(); }
    }

    public static void Log(string message) => Add(Time.realtimeSinceStartup, message);

    public static void Add(float time, string message)
    {
        string line = $"[{time.ToString("0.0", CultureInfo.InvariantCulture)}s] {message}";
        lock (_lock)
        {
            _entries.Add(line);
            if (_entries.Count > Capacity)
                _entries.RemoveRange(0, _entries.Count - Capacity);
        }
    }

    public static string DescribeConversion(IDictionary<string, object> data)
    {
        return $"af_status={Field(data, "af_status")}, media_source={Field(data, "media_source")}, campaign={Field(data, "campaign")}";
    }

    public static void Clear()
    {
        lock (_lock) _entries.Clear();
        AfCallback = null;
        FirebaseCampaignName = null;
        RemoteFetchInfo = null;
    }

    private static string Field(IDictionary<string, object> data, string key)
    {
        if (data == null || !data.TryGetValue(key, out var value) || value == null)
            return "-";

        string text = value.ToString().Trim();
        return text.Length == 0 ? "-" : text;
    }
}
#endif
