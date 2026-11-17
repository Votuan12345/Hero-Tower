using Firebase.Analytics;
using HeroTower.Entities;

public static class ItemAnalytics
{
    public static void LogItemCollect(ItemDataSO itemData)
    {
        if (itemData == null) return;
        if (!TryParse(itemData.displayName, out var itemName, out var itemType, out var itemTier)) return;

        FirebaseAnalytics.LogEvent("item_collect",
            new Parameter("item_name", itemName),
            new Parameter("item_type", itemType),
            new Parameter("item_tier", itemTier));
    }

    public static bool TryParse(string displayName, out string itemName, out string itemType, out int itemTier)
    {
        itemName = null;
        itemType = null;
        itemTier = 0;
        if (string.IsNullOrEmpty(displayName)) return false;

        string[] parts = displayName.Split(' ');
        itemName = displayName.ToLower().Replace(" ", "_");
        itemType = parts[0].ToLower();
        itemTier = parts.Length < 2 ? 0 : parts[1] switch
        {
            "I" => 1,
            "II" => 2,
            "III" => 3,
            "IV" => 4,
            "V" => 5,
            _ => 0
        };
        return true;
    }
}
