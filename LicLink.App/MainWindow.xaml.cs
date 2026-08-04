using System.Reflection;
using System.Windows;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Windows.Input;
using LicLink.App.ViewModels;

namespace LicLink.App;

public partial class MainWindow : Window
{
    private readonly NotifyIcon _notifyIcon;

    public MainWindow()
    {
        InitializeComponent();
        Activated += MainWindow_Activated;
        StateChanged += MainWindow_StateChanged;

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0";
        Title = $"LicLink - by Pedro - Version {version}";

        _notifyIcon = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "LicLink",
            Visible = false
        };
        _notifyIcon.DoubleClick += NotifyIcon_DoubleClick;
    }

    private async void MainWindow_Activated(object? sender, EventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        await viewModel.RefreshOnMainWindowActivatedAsync();
    }

    public void RestoreFromTray()
    {
        _notifyIcon.Visible = false;

        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    protected override void OnClosed(EventArgs e)
    {
        _notifyIcon.Visible = false;
        _notifyIcon.DoubleClick -= NotifyIcon_DoubleClick;
        _notifyIcon.Dispose();
        base.OnClosed(e);
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState != WindowState.Minimized)
        {
            return;
        }

        _notifyIcon.Visible = true;
        Hide();
    }

    private void NotifyIcon_DoubleClick(object? sender, EventArgs e)
    {
        RestoreFromTray();
    }

    private void LogArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.ToggleLogPreview();
        }
    }

    private static Icon LoadTrayIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Bilder", "Toolicon.ico");
        if (File.Exists(iconPath))
        {
            return new Icon(iconPath);
        }

        return SystemIcons.Application;
    }
}
