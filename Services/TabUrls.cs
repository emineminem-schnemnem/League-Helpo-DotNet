namespace LeagueHelpoWithDotnet.Services;

// Same addresses as the urlTemplate functions in index.html.
public static class TabUrls
{
    public static string Opgg(string user, string tag, string region) =>
        $"https://www.op.gg/summoners/{region.ToLowerInvariant()}/{Encode(user)}-{Encode(tag)}";

    public static string Xdx(string user, string tag) =>
        $"https://xdx.gg/{Encode(user)}-{Encode(tag)}";

    public static string ChampMastery(string user, string tag, string region) =>
        $"https://championmastery.gg/player?riotId={Encode(user)}%23{Encode(tag)}&region={region}&lang=de_DE";

    public static string Normalize(string url)
    {
        if (url.Length == 0) return url;
        bool hasScheme = url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                      || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        return hasScheme ? url : "https://" + url;
    }

    // Like JavaScript's encodeURIComponent, which leaves ! ' ( ) * as they are.
    private static string Encode(string value) =>
        Uri.EscapeDataString(value)
           .Replace("%21", "!").Replace("%27", "'")
           .Replace("%28", "(").Replace("%29", ")").Replace("%2A", "*");
}
