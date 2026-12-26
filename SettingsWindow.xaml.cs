using System.Windows;
using LeagueHelpoWithDotnet.Services;
using LeagueHelpoWithDotnet.ViewModels;

namespace LeagueHelpoWithDotnet;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsStore store, Action onSaved)
    {
        InitializeComponent();
        var viewModel = new SettingsViewModel(store);
        viewModel.Saved += () =>
        {
            Close();
            onSaved();
        };
        DataContext = viewModel;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
