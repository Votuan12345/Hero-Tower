using System.Globalization;
using Firebase.Analytics;
using HeroTower.Level;

// Event Level_start / Level_end theo sheet "Event tracking". Level gửi lên tính từ 1.
// Mọi param gửi dạng string (yêu cầu bên GD).
public static class LevelAnalytics
{
    public static void LogLevelStart(LevelAttemptStart start)
    {
        FirebaseAnalytics.LogEvent("Level_start",
            new Parameter("level", ToParam(start.LevelId + 1)),
            new Parameter("play_index", ToParam(start.PlayIndex)),
            new Parameter("lose_index", ToParam(start.LoseIndex)));
    }

    public static void LogLevelEnd(LevelAttemptEnd end, long durationSec)
    {
        if (end.Result == LevelAttemptResult.Lose)
        {
            FirebaseAnalytics.LogEvent("Level_end",
                new Parameter("level", ToParam(end.LevelId + 1)),
                new Parameter("lose_index", ToParam(end.LoseIndex)),
                new Parameter("result", ToResultValue(end.Result)),
                new Parameter("revive_count", ToParam(end.ReviveCount)),
                new Parameter("duration", ToParam(durationSec)),
                new Parameter("lose_reason", ToLoseReasonValue(end.LoseReason)));
            return;
        }

        FirebaseAnalytics.LogEvent("Level_end",
            new Parameter("level", ToParam(end.LevelId + 1)),
            new Parameter("lose_index", ToParam(end.LoseIndex)),
            new Parameter("result", ToResultValue(end.Result)),
            new Parameter("revive_count", ToParam(end.ReviveCount)),
            new Parameter("duration", ToParam(durationSec)));
    }

    private static string ToParam(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static string ToResultValue(LevelAttemptResult result) => result switch
    {
        LevelAttemptResult.Win => "win",
        LevelAttemptResult.Lose => "lose",
        LevelAttemptResult.Quit => "quit",
        _ => "exit"
    };

    private static string ToLoseReasonValue(LevelLoseReason reason) =>
        reason == LevelLoseReason.Timeout ? "timeout" : "combat";
}
