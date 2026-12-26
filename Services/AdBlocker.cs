using System.IO;
using Microsoft.Web.WebView2.Core;

namespace LeagueHelpoWithDotnet.Services;

// Uses Adblock Plus if its unpacked extension is available, otherwise our own block list.
public static class AdBlocker
{
    public static readonly string ExtensionFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "League-Helpo", "AdblockPlus");

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static string? _pendingError;

    public static bool Enabled { get; set; } = true;
    public static string Status { get; private set; } = "Open a web tab to load the ad blocker.";

    public static bool WillBeInstalled => AdblockInstaller.WillBeInstalled(ExtensionFolder);

    // Carries out an install or uninstall chosen before the last restart.
    public static void ApplyPendingChanges()
    {
        try
        {
            AdblockInstaller.ApplyPending(ExtensionFolder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _pendingError = $"Could not finish the last change, will retry at next start: {ex.Message}";
        }
    }

    public static Task InstallAsync() => AdblockInstaller.DownloadAsync(ExtensionFolder,
        CoreWebView2Environment.GetAvailableBrowserVersionString());

    public static Task UninstallAsync()
    {
        AdblockInstaller.StageRemoval(ExtensionFolder);
        return Task.CompletedTask;
    }

    // Must finish before the web view's first navigation.
    public static async Task ApplyAsync(CoreWebView2 web)
    {
        CoreWebView2BrowserExtension? adblockPlus = null;
        string? error = null;

        // One at a time, so two new web views don't both install the extension.
        await Gate.WaitAsync();
        try
        {
            // Asked for every time: an object kept from a closed web view stops working.
            var extensions = await web.Profile.GetBrowserExtensionsAsync();
            adblockPlus = extensions.FirstOrDefault(
                x => x.Name.Contains("Adblock Plus", StringComparison.OrdinalIgnoreCase));

            if (!File.Exists(Path.Combine(ExtensionFolder, "manifest.json")))
            {
                if (adblockPlus != null) await adblockPlus.RemoveAsync();
                adblockPlus = null;
            }
            else
            {
                if (adblockPlus == null && Enabled)
                    adblockPlus = await web.Profile.AddBrowserExtensionAsync(ExtensionFolder);
                if (adblockPlus != null && adblockPlus.IsEnabled != Enabled)
                    await adblockPlus.EnableAsync(Enabled);
            }
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }
        finally
        {
            Gate.Release();
        }

        bool useBuiltIn = Enabled && (adblockPlus == null || error != null);
        if (useBuiltIn) AttachBuiltIn(web);

        Status = error != null ? $"Adblock Plus failed: {error}" + (useBuiltIn ? " Using the built-in list." : "")
            : !Enabled ? "Ad blocking is off."
            : adblockPlus != null ? "Using Adblock Plus."
            : "Using the built-in list.";
        if (_pendingError != null) Status += " " + _pendingError;
    }

    private static void AttachBuiltIn(CoreWebView2 web)
    {
        // Only requests to listed domains reach the handler.
        foreach (var domain in AdRules.Domains)
        {
            foreach (var pattern in new[] { $"*://{domain}/*", $"*://*.{domain}/*" })
            {
                // All source kinds, so iframes and service workers are covered too.
                web.AddWebResourceRequestedFilter(pattern, CoreWebView2WebResourceContext.All,
                    CoreWebView2WebResourceRequestSourceKinds.All);
            }
        }

        web.WebResourceRequested += (_, e) =>
        {
            if (Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var url) && AdRules.IsBlocked(url))
                e.Response = web.Environment.CreateWebResourceResponse(null, 403, "Blocked", "");
        };
    }
}
