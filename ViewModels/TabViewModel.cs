using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LeagueHelpoWithDotnet.ViewModels;

public partial class TabViewModel : ObservableObject
{
    public TabViewModel(string id, string label, string icon, string? url = null, bool missingName = false)
    {
        Id = id;
        Label = label;
        Icon = icon;
        Url = url;
        MissingName = missingName;

        SubTabs.CollectionChanged += (_, _) => OnPropertyChanged(nameof(CanClose));
        if (!string.IsNullOrEmpty(url))
        {
            SubTabs.Add(new SubTabViewModel(url, label) { IsMain = true });
            Select(SubTabs[0]);
        }
    }

    public string Id { get; }
    public string Label { get; }
    public string Caption => Label.ToUpperInvariant();
    public string Icon { get; }
    public string? Url { get; }
    public bool MissingName { get; }

    public ObservableCollection<SubTabViewModel> SubTabs { get; } = [];
    public bool CanClose => SubTabs.Count > 1;

    [ObservableProperty]
    private bool _isActive;

    [ObservableProperty]
    private SubTabViewModel? _activeSubTab;

    // The view listens and sends this sub-tab's web view back to the start.
    public event Action<SubTabViewModel>? ResetRequested;

    public void OpenSubTab(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return;

        var sub = new SubTabViewModel(url, uri.Host);
        SubTabs.Add(sub);
        Select(sub);
    }

    // Puts the main page back to the tab's base address. Other sub-tabs stay.
    public void Reset()
    {
        if (string.IsNullOrEmpty(Url)) return;

        var main = SubTabs.FirstOrDefault(s => s.IsMain);
        if (main != null)
        {
            Select(main);
            ResetRequested?.Invoke(main);
            return;
        }

        // The main sub-tab was closed, so bring it back in first place.
        var fresh = new SubTabViewModel(Url, Label) { IsMain = true };
        SubTabs.Insert(0, fresh);
        Select(fresh);
    }

    [RelayCommand]
    private void Select(SubTabViewModel sub)
    {
        foreach (var s in SubTabs) s.IsActive = s == sub;
        ActiveSubTab = sub;
    }

    // The last sub-tab can't be closed.
    [RelayCommand]
    private void Close(SubTabViewModel sub)
    {
        int index = SubTabs.IndexOf(sub);
        if (index < 0 || !CanClose) return;

        SubTabs.RemoveAt(index);
        if (sub.IsActive) Select(SubTabs[Math.Min(index, SubTabs.Count - 1)]);
    }
}
