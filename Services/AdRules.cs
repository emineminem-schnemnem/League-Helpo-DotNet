namespace LeagueHelpoWithDotnet.Services;

// AD_HOSTS from main.js. A domain also covers all of its subdomains.
public static class AdRules
{
    private static readonly string[] BlockedDomains =
    [
        "doubleclick.net",
        "googlesyndication.com",
        "googleadservices.com",
        "google-analytics.com",
        "googletagmanager.com",
        "googletagservices.com",
        "adnxs.com",
        "adroll.com",
        "advertising.com",
        "amazon-adsystem.com",
        "adsafeprotected.com",
        "adsrvr.org",
        "criteo.com",
        "criteo.net",
        "casalemedia.com",
        "openx.net",
        "rubiconproject.com",
        "pubmatic.com",
        "smartadserver.com",
        "taboola.com",
        "outbrain.com",
        "sharethrough.com",
        "appnexus.com",
        "bidswitch.net",
        "sovrn.com",
        "media.net",
        "moatads.com",
        "bidtheater.com",
        "adition.com",
        "sitescout.com",
        "360yield.com",
        "everesttech.net",
        "scorecardresearch.com",
        "quantserve.com",
        "hotjar.com",
        "segment.com",
        "segment.io",
        "mixpanel.com",
        "amplitude.com",
        "fullstory.com",
        "clarity.ms",
    ];

    // These two are only blocked for certain paths.
    public static IEnumerable<string> Domains => [.. BlockedDomains, "facebook.com", "facebook.net"];

    public static bool IsBlocked(Uri url)
    {
        if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps) return false;

        string host = url.Host;
        bool On(string domain) =>
            host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);

        return BlockedDomains.Any(On)
            || (On("facebook.com") && url.AbsolutePath.StartsWith("/tr/", StringComparison.Ordinal))
            || (On("facebook.net") && url.PathAndQuery == "/en_US/fbevents.js");
    }
}
