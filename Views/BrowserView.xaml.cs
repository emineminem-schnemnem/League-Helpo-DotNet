using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LeagueHelpoWithDotnet.Services;
using LeagueHelpoWithDotnet.ViewModels;
using Microsoft.Web.WebView2.Core;

namespace LeagueHelpoWithDotnet.Views;

public partial class BrowserView : UserControl
{
    private readonly SubTabViewModel _subTab;
    private readonly Action<string> _openWindow;
    private readonly bool _isOpgg;
    private bool _initialLoadDone;
    private bool _manualReload;
    private int _loadCount;

    public BrowserView(SubTabViewModel subTab, bool isOpgg, Action<string> openWindow)
    {
        InitializeComponent();
        _subTab = subTab;
        _isOpgg = isOpgg;
        _openWindow = openWindow;
        // OP.GG: dark instead of white until the page paints. Same color as BgDeep.
        // Has to be set before the web view starts.
        if (isOpgg) Browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(0x07, 0x0B, 0x14);
        _ = StartAsync(subTab.Url);
    }

    private async Task StartAsync(string url)
    {
        try
        {
            await Browser.EnsureCoreWebView2Async(await WebEnvironment.GetAsync());
            Browser.CoreWebView2.NavigationStarting += OnNavigationStarting;
            Browser.CoreWebView2.NavigationCompleted += OnNavigationCompleted;
            Browser.CoreWebView2.NewWindowRequested += OnNewWindowRequested;
            await AdBlocker.ApplyAsync(Browser.CoreWebView2); // must be before the first navigation
            // Runs in every new page, so the ads stay hidden after reloads too.
            if (_isOpgg && AdBlocker.Enabled)
                await Browser.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(OpggAdHider.Script);
            Browser.CoreWebView2.Navigate(url);
        }
        catch (Exception ex)
        {
            Browser.Visibility = Visibility.Collapsed;
            ErrorText.Text = $"Could not open {url}\n\n{ex.Message}";
            ErrorText.Visibility = Visibility.Visible;
        }
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        var url = e.Uri;
        // Create the next web view after this event has returned.
        Dispatcher.BeginInvoke(() => _openWindow(url));
    }

    // OP.GG reloads by itself; the bar stays hidden for that.
    private bool HideBar => _isOpgg && _initialLoadDone && !_manualReload;

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (HideBar) return;
        _loadCount++;
        AnimateBar(0.4);
    }

    private async void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (HideBar) return;

        if (_isOpgg && !_initialLoadDone)
        {
            _initialLoadDone = true;
            _manualReload = false;
        }

        _subTab.SetPageTitle(Browser.CoreWebView2.DocumentTitle);

        int load = _loadCount;
        AnimateBar(1);
        await Task.Delay(400);
        if (load == _loadCount) AnimateBar(0);
    }

    private void AnimateBar(double to) =>
        LoadingScale.BeginAnimation(ScaleTransform.ScaleXProperty,
            new DoubleAnimation(to, TimeSpan.FromMilliseconds(300)));

    public void Reload()
    {
        if (Browser.CoreWebView2 == null) return;
        if (_isOpgg) _manualReload = true;
        Browser.CoreWebView2.Reload();
    }

    public void GoHome()
    {
        if (Browser.CoreWebView2 == null) return;
        if (_isOpgg) _manualReload = true; // show the loading bar
        Browser.CoreWebView2.Navigate(_subTab.Url);
    }

    public void Close() => Browser.Dispose();
}
