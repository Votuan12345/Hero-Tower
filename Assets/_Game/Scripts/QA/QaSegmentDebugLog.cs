#if QA_SEGMENT || UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// QA build only (QA_SEGMENT; Editor for tests): realtime RC / level set state + ordered timeline
// shown by QaSegmentOverlay. Hooks that write here are all inside #if QA_SEGMENT.
public static class QaSegmentDebugLog
{
    public const int Capacity = 60;

    private static readonly List<string> _entries = new List<string>();
    private static readonly object _lock = new object();

    // Last RC fetch status (RC drives the Inter timings and the level set).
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

    public static void Clear()
    {
        lock (_lock) _entries.Clear();
        RemoteFetchInfo = null;
    }
}
#endif
