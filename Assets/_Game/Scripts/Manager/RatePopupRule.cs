/// <summary>
/// Lịch hiển thị popup Rate: lần đầu ở end level FirstLevel, sau đó cứ Interval level
/// tính từ level mà popup thực sự hiển thị gần nhất. Dừng hẳn khi user đã bấm Rate.
/// Level ở đây là level hiển thị (bắt đầu từ 1).
/// </summary>
public static class RatePopupRule
{
    public const int FirstLevel = 5;
    public const int Interval = 5;

    public static bool IsDue(int completedLevel, int lastShownLevel, bool hasRated)
    {
        if (hasRated) return false;

        int dueLevel = lastShownLevel <= 0 ? FirstLevel : lastShownLevel + Interval;
        return completedLevel >= dueLevel;
    }
}
