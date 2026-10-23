internal class FirebaseImpressionTracking
{
    internal static void LogImpression(string ad_platform, string ad_source, string ad_unit_name, string ad_format, double revenue, string currencyCode = "USD")
    {
        var impressionParameters = new[] {
          new Firebase.Analytics.Parameter("ad_platform", ad_platform),
          new Firebase.Analytics.Parameter("ad_source", ad_source),
          new Firebase.Analytics.Parameter("ad_unit_name", ad_unit_name),
          new Firebase.Analytics.Parameter("ad_format", ad_format),
          new Firebase.Analytics.Parameter("value", revenue),
          new Firebase.Analytics.Parameter("currency", currencyCode),
        };
        Firebase.Analytics.FirebaseAnalytics.LogEvent("ad_impression", impressionParameters);
    }
}
