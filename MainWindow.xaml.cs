using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using LeagueHelpoWithDotnet.Services;
using LeagueHelpoWithDotnet.ViewModels;
using LeagueHelpoWithDotnet.Views;

namespace LeagueHelpoWithDotnet;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AdBlocker.ApplyPendingChanges(); // before any web view exists
        var store = new SettingsStore();
        AdBlocker.Enabled = store.Current.AdblockEnabled;
        var viewModel = new MainViewModel(store);
        DataContext = viewModel;

        _notes = new NotesView(store) { Visibility = Visibility.Collapsed };
        NotesHost.Children.Add(_notes);
        Closing += (_, _) => _notes.SaveIfPending();
        viewModel.SettingsRequested += () => ShowSettings(store, viewModel);

        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.ActiveTab)) ShowTab(viewModel.ActiveTab);
        };
        Loaded += (_, _) => ShowTab(viewModel.ActiveTab);

        // Also arrives while a web page has the focus, and replaces its own Ctrl+R.
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.R || Keyboard.Modifiers != ModifierKeys.Control) return;
            if (!e.IsRepeat) viewModel.ActiveTab?.Reset();
            e.Handled = true;
        };
    }

    private readonly Dictionary<TabViewModel, WebTabView> _webViews = [];
    private readonly NotesView _notes;

    private SettingsWindow? _settings;

    // Not modal, and only one at a time.
    private void ShowSettings(SettingsStore store, MainViewModel viewModel)
    {
        if (_settings != null)
        {
            _settings.Activate();
            return;
        }

        _settings = new SettingsWindow(store, () =>
        {
            AdBlocker.Enabled = store.Current.AdblockEnabled;
            RebuildTabs(viewModel); // new web views pick up the setting
        }) { Owner = this };
        _settings.Closed += (_, _) => _settings = null;
        _settings.Show();
    }

    private void RebuildTabs(MainViewModel viewModel)
    {
        foreach (var view in _webViews.Values) view.Close();
        _webViews.Clear();
        WebHost.Children.Clear();
        viewModel.Reload();
    }

    // A web view is created the first time its tab is shown, then kept alive.
    private void ShowTab(TabViewModel? tab)
    {
        foreach (var view in _webViews.Values) view.Visibility = Visibility.Collapsed;
        _notes.Visibility = tab?.Id == "notes" ? Visibility.Visible : Visibility.Collapsed;
        if (tab == null || string.IsNullOrEmpty(tab.Url)) return;

        if (!_webViews.TryGetValue(tab, out var web))
        {
            web = new WebTabView(tab);
            _webViews.Add(tab, web);
            WebHost.Children.Add(web);
        }
        web.Visibility = Visibility.Visible;
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    // A maximized window with a custom title bar can stick out past the screen.
    // Measure by how much and pad the content by exactly that.
    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        QueueBoundsFix();
    }

    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);
        QueueBoundsFix();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        QueueBoundsFix();
    }

    // Run after Windows has finished moving and resizing the window.
    private void QueueBoundsFix() => Dispatcher.BeginInvoke(FixMaximizedBounds, DispatcherPriority.Background);

    private void FixMaximizedBounds()
    {
        const int MONITOR_DEFAULTTONEAREST = 2;
        var margin = new Thickness(0);
        var hwnd = new WindowInteropHelper(this).Handle;
        var monitor = new MONITORINFO { Size = Marshal.SizeOf<MONITORINFO>() };

        if (WindowState == WindowState.Maximized
            && GetWindowRect(hwnd, out var window)
            && GetMonitorInfo(MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST), ref monitor))
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            margin = new Thickness(
                Math.Max(0, monitor.Work.Left - window.Left) / dpi.DpiScaleX,
                Math.Max(0, monitor.Work.Top - window.Top) / dpi.DpiScaleY,
                Math.Max(0, window.Right - monitor.Work.Right) / dpi.DpiScaleX,
                Math.Max(0, window.Bottom - monitor.Work.Bottom) / dpi.DpiScaleY);
        }

        Root.Margin = margin;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int Size;
        public RECT Monitor, Work;
        public int Flags;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
}
