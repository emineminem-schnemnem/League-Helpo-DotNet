using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LeagueHelpoWithDotnet.Services;

namespace LeagueHelpoWithDotnet.ViewModels;

public partial class RegionOption : ObservableObject
{
    public required string Name { get; init; }

    [ObservableProperty]
    private bool _isSelected;
}

// Edits copies of the settings, so closing without saving discards everything.
public partial class SettingsViewModel : ObservableObject
{
    private static readonly string[] RegionNames =
        ["EUW", "EUNE", "NA", "KR", "OCE", "BR", "LAN", "LAS", "RU", "TR", "JP"];

    private readonly SettingsStore _store;

    public string Username { get; set; }
    public string Tag { get; set; }
    public bool AdblockEnabled { get; set; }

    [ObservableProperty]
    private string _adblockStatus = AdBlocker.Status;

    public bool CanInstall => !AdBlocker.WillBeInstalled;
    public bool CanUninstall => AdBlocker.WillBeInstalled;

    // Cancel does not undo these; they take effect at the next start.
    [RelayCommand]
    private Task InstallAdblock() => ChangeAdblock(AdBlocker.InstallAsync, "Downloading…",
        "Downloaded. Close and reopen the app to finish.");

    [RelayCommand]
    private Task UninstallAdblock() => ChangeAdblock(AdBlocker.UninstallAsync, "Preparing…",
        "Close and reopen the app to finish uninstalling.");

    private async Task ChangeAdblock(Func<Task> change, string busy, string done)
    {
        AdblockStatus = busy;
        try
        {
            await change();
            AdblockStatus = done;
        }
        catch (Exception ex)
        {
            AdblockStatus = $"Failed: {ex.Message}";
        }

        OnPropertyChanged(nameof(CanInstall));
        OnPropertyChanged(nameof(CanUninstall));
    }
    public List<RegionOption> Regions { get; }
    public ObservableCollection<ExtraTab> ExtraTabs { get; }

    public event Action? Saved;

    public SettingsViewModel(SettingsStore store)
    {
        _store = store;
        var current = store.Current;

        Username = current.Username;
        Tag = current.Tag;
        AdblockEnabled = current.AdblockEnabled;
        Regions = [.. RegionNames.Select(r => new RegionOption { Name = r, IsSelected = r == current.Region })];
        ExtraTabs = new(current.ExtraTabs.Select(t => new ExtraTab { Label = t.Label, Url = t.Url }));
    }

    [RelayCommand]
    private void AddTab() => ExtraTabs.Add(new ExtraTab());

    [RelayCommand]
    private void RemoveTab(ExtraTab tab) => ExtraTabs.Remove(tab);

    [RelayCommand]
    private void Save()
    {
        var current = _store.Current;
        current.Username = Username.Trim();
        current.Tag = Tag.Trim();
        current.AdblockEnabled = AdblockEnabled;
        current.Region = Regions.FirstOrDefault(r => r.IsSelected)?.Name ?? current.Region;
        current.ExtraTabs = [.. ExtraTabs.Where(t => t.Url.Length > 0)];
        _store.Save();
        Saved?.Invoke();
    }
}
