using Cysharp.Text;

public static class MoneyFormatter
{
    private static readonly string[] MoneyUnits =
    {
        "", "K", "M", "B", "T"
    };

    /// <summary>
    /// Formats a money value with a custom style
    /// </summary>
    /// <param name="displayValue">Value to format</param>
    /// <param name="prefix">Text shown before the value (e.g. "$", "Coin: ")</param>
    /// <param name="format">Number format (e.g. "0", "0.0", "0.00")</param>
    public static Utf16ValueStringBuilder Format(int displayValue, string prefix = "", string format = "auto")
    {
        var sb = ZString.CreateStringBuilder();
        if (!string.IsNullOrEmpty(prefix))
            sb.Append(prefix);
        if (displayValue < 0)
            return sb;
        double money = displayValue;
        int unitIndex = 0;
        while (money >= 1000 && unitIndex < MoneyUnits.Length - 1)
        {
            money /= 1000d;
            unitIndex++;
        }

        // Auto-detect format based on decimal value
        if (format == "auto")
        {
            format = (money % 1 == 0) ? "0" : "0.0";
        }

        sb.Append(money.ToString(format));
        sb.Append(MoneyUnits[unitIndex]);
        return sb;
    }
}