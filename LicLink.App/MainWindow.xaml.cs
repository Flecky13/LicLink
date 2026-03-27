using System.Reflection;
using System.Windows;
using LicLink.App.ViewModels;

namespace LicLink.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Activated += MainWindow_Activated;

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0";
        Title = $"LicLink - by Pedro - Version {version}";
    }

    private async void MainWindow_Activated(object? sender, EventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        await viewModel.RefreshOnMainWindowActivatedAsync();
    }
}
