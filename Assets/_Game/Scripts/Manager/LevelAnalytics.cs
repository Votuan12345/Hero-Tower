using Firebase.Analytics;
using HeroTower.Level;

// Event Level_start / Level_end theo sheet "Event tracking". Level gửi lên tính từ 1.
public static class LevelAnalytics
{
    public static void LogLevelStart(LevelAttemptStart start)
    {
        FirebaseAnalytics.LogEvent("Level_start",
            new Parameter("level", start.LevelId + 1),
            new Parameter("play_index", start.PlayIndex),
            new Parameter("lose_index", start.LoseIndex));
    }

    public static void LogLevelEnd(LevelAttemptEnd end, long durationSec)
    {
        if (end.Result == LevelAttemptResult.Lose)
        {
            FirebaseAnalytics.LogEvent("Level_end",
                new Parameter("level", end.LevelId + 1),
                new Parameter("lose_index", end.LoseIndex),
                new Parameter("result", ToResultValue(end.Result)),
                new Parameter("revive_count", end.ReviveCount),
                new Parameter("duration", durationSec),
                new Parameter("lose_reason", ToLoseReasonValue(end.LoseReason)));
            return;
        }

        FirebaseAnalytics.LogEvent("Level_end",
            new Parameter("level", end.LevelId + 1),
            new Parameter("lose_index", end.LoseIndex),
            new Parameter("result", ToResultValue(end.Result)),
            new Parameter("revive_count", end.ReviveCount),
            new Parameter("duration", durationSec));
    }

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
