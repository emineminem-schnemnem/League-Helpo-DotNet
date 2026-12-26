using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LeagueHelpoWithDotnet.ViewModels;

namespace LeagueHelpoWithDotnet.Views;

// One sidebar tab: the sub-tab strip and one web view per sub-tab.
public partial class WebTabView : UserControl
{
    private readonly TabViewModel _tab;
    private readonly Dictionary<SubTabViewModel, BrowserView> _pages = [];

    public WebTabView(TabViewModel tab)
    {
        InitializeComponent();
        _tab = tab;
        DataContext = tab;

        foreach (var sub in tab.SubTabs) AddPage(sub);
        ShowActivePage();

        tab.SubTabs.CollectionChanged += OnSubTabsChanged;
        tab.ResetRequested += sub =>
        {
            if (_pages.TryGetValue(sub, out var page)) page.GoHome();
        };
        tab.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TabViewModel.ActiveSubTab)) ShowActivePage();
        };
    }

    // Called before the tabs are rebuilt.
    public void Close()
    {
        foreach (var page in _pages.Values) page.Close();
        _pages.Clear();
        Pages.Children.Clear();
    }

    private void AddPage(SubTabViewModel sub)
    {
        var page = new BrowserView(sub, _tab.Id == "opgg", _tab.OpenSubTab)
        {
            Visibility = Visibility.Collapsed
        };
        _pages.Add(sub, page);
        Pages.Children.Add(page);
    }

    private void OnSubTabsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null)
        {
            foreach (SubTabViewModel sub in e.OldItems)
            {
                if (!_pages.Remove(sub, out var page)) continue;
                Pages.Children.Remove(page);
                page.Close();
            }
        }

        if (e.NewItems != null)
        {
            foreach (SubTabViewModel sub in e.NewItems) AddPage(sub);
        }
    }

    private void ShowActivePage()
    {
        foreach (var (sub, page) in _pages)
            page.Visibility = sub == _tab.ActiveSubTab ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Reload_Click(object sender, RoutedEventArgs e)
    {
        if (_tab.ActiveSubTab is { } active && _pages.TryGetValue(active, out var page)) page.Reload();
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => _tab.Reset();

    // The strip has no scrollbar, so the mouse wheel scrolls it sideways.
    private void Strip_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        var strip = (ScrollViewer)sender;
        strip.ScrollToHorizontalOffset(strip.HorizontalOffset - e.Delta);
        e.Handled = true;
    }
}
