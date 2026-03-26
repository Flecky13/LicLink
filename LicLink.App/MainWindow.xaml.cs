using System.Reflection;
using System.Windows;

namespace LicLink.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0";
        Title = $"LicLink - by Pedro - Version {version}";
    }
}
