using System.IO;
using Microsoft.Web.WebView2.Core;

namespace LeagueHelpoWithDotnet.Services;

// One browser profile for all tabs, like partition="persist:main".
public static class WebEnvironment
{
    private static readonly Lazy<Task<CoreWebView2Environment>> Shared = new(() =>
        CoreWebView2Environment.CreateAsync(
            options: new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true },
            userDataFolder: Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "League-Helpo", "WebView2")));

    public static Task<CoreWebView2Environment> GetAsync() => Shared.Value;
}
