using System.Reflection;
using System.Windows;
using System.Drawing;
using System.Windows.Forms;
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
            Icon = SystemIcons.Application,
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
}
