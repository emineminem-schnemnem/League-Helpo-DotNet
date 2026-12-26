using CommunityToolkit.Mvvm.ComponentModel;

namespace LeagueHelpoWithDotnet.ViewModels;

public partial class SubTabViewModel(string url, string title) : ObservableObject
{
    public string Url { get; } = url;

    // The sub-tab showing the sidebar tab's own page, not one opened from a link.
    public bool IsMain { get; init; }

    [ObservableProperty]
    private string _title = title;

    [ObservableProperty]
    private bool _isActive;

    public void SetPageTitle(string pageTitle)
    {
        var text = pageTitle.Length > 0 ? pageTitle : Url;
        Title = text.Length > 24 ? text[..22] + "…" : text;
    }
}
