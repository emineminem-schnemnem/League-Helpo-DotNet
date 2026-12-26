using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LeagueHelpoWithDotnet.Services;

namespace LeagueHelpoWithDotnet.ViewModels;

public partial class MainViewModel : ObservableObject
{
    // SVG icons from index.html (24x24), written as WPF path data.
    private const string OpggIcon = "M2,12 A10,10 0 1 1 22,12 A10,10 0 1 1 2,12 Z M12,8 L12,12 L15,15";
    private const string XdxIcon = "M12,2 L2,7 L12,12 L22,7 Z M2,17 L12,22 L22,17 M2,12 L12,17 L22,12";
    private const string MasteryIcon = "M22,12 L18,12 L15,21 L9,3 L6,12 L2,12";
    private const string NotesIcon = "M14,2 H6 A2,2 0 0 0 4,4 V20 A2,2 0 0 0 6,22 H18 A2,2 0 0 0 20,20 V8 Z " +
                                     "M14,2 L14,8 L20,8 M16,13 L8,13 M16,17 L8,17 M10,9 L8,9";
    private const string ExtraIcon = "M18,13 V19 A2,2 0 0 1 16,21 H5 A2,2 0 0 1 3,19 V8 A2,2 0 0 1 5,6 H11 " +
                                     "M15,3 L21,3 L21,9 M10,14 L21,3";

    private readonly SettingsStore _store;

    public ObservableCollection<TabViewModel> Tabs { get; } = [];

    [ObservableProperty]
    private TabViewModel? _activeTab;

    public MainViewModel(SettingsStore store)
    {
        _store = store;
        LoadTabs();
        Activate(Tabs[0]);
    }

    // After saving settings: rebuild the tabs and stay on the same one.
    public void Reload()
    {
        var previousId = ActiveTab?.Id;
        LoadTabs();
        Activate(Tabs.FirstOrDefault(t => t.Id == previousId) ?? Tabs[0]);
    }

    private void LoadTabs()
    {
        Tabs.Clear();
        var c = _store.Current;
        bool noName = c.Username.Length == 0;

        Tabs.Add(new("opgg", "OP.GG", OpggIcon,
            noName ? null : TabUrls.Opgg(c.Username, c.Tag, c.Region), noName));
        Tabs.Add(new("XDX", "XDX.GG", XdxIcon,
            noName ? null : TabUrls.Xdx(c.Username, c.Tag), noName));
        Tabs.Add(new("lolalytics", "Champ Mastery", MasteryIcon,
            noName ? null : TabUrls.ChampMastery(c.Username, c.Tag, c.Region), noName));
        Tabs.Add(new("notes", "Notes", NotesIcon));

        for (int i = 0; i < c.ExtraTabs.Count; i++)
        {
            var extra = c.ExtraTabs[i];
            var label = extra.Label.Length > 0 ? extra.Label : "Tab";
            Tabs.Add(new($"extra_{i}", label, ExtraIcon, TabUrls.Normalize(extra.Url)));
        }
    }

    [RelayCommand]
    private void Activate(TabViewModel tab)
    {
        foreach (var t in Tabs) t.IsActive = t == tab;
        ActiveTab = tab;
    }

    public event Action? SettingsRequested;

    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();
}
