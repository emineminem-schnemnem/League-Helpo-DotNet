using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LeagueHelpoWithDotnet.Services;

namespace LeagueHelpoWithDotnet.Views;

public partial class NotesView : UserControl
{
    private readonly SettingsStore _store;
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool _unsaved;

    public NotesView(SettingsStore store)
    {
        InitializeComponent();
        _store = store;

        Editor.Text = store.Current.Notes;
        Placeholder.Visibility = Editor.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        // Loading the text is not an edit.
        _saveTimer.Stop();
        _unsaved = false;
        Status.Text = "Auto-saved";

        _saveTimer.Tick += (_, _) => Save();
    }

    private void Editor_TextChanged(object sender, TextChangedEventArgs e)
    {
        Placeholder.Visibility = Editor.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_store == null) return;

        _unsaved = true;
        Status.Text = "Unsaved…";
        _saveTimer.Stop(); // restart the 2 seconds
        _saveTimer.Start();
    }

    private void Save_Click(object sender, RoutedEventArgs e) => Save();

    // Called when the app closes.
    public void SaveIfPending()
    {
        if (_unsaved) Save();
    }

    private void Save()
    {
        _saveTimer.Stop();
        _store.Current.Notes = Editor.Text.Replace("\r\n", "\n");
        try
        {
            _store.Save();
            _unsaved = false;
            Status.Text = "Saved ✓";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Save failed";
        }
    }
}
