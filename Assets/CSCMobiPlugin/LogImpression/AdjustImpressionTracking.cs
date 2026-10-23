using AdjustSdk;

internal class AdjustImpressionTracking
{
    internal static void LogImpression(AdjustAdRevenue adjustAdRevenue,string adSource, string adUnitName, string adFormat, double revenue, string currencyCode="USD", string placement = null)
    {
        // set revenue and currency
        adjustAdRevenue.SetRevenue(revenue, currencyCode);
        // optional parameters
        adjustAdRevenue.AdRevenueNetwork = adSource;
        adjustAdRevenue.AdRevenueUnit = adUnitName;
        if (!string.IsNullOrEmpty(placement))
        {
            adjustAdRevenue.AdRevenuePlacement = placement;
        }
        // track ad revenue
        adjustAdRevenue.AddCallbackParameter("ad_format", adFormat);
        Adjust.TrackAdRevenue(adjustAdRevenue);

    }
}
