using System.Windows;
using System.Windows.Controls;
using LicLink.App.Models;
using LicLink.App.Services;

namespace LicLink.App;

public partial class ConfigurationWindow : Window
{
    private readonly AppConfig _config;
    private readonly AppConfigLoader _configLoader;
    private readonly FileLogger? _logger;

    public ConfigurationWindow(AppConfig config, FileLogger? logger = null)
    {
        _config = config;
        _logger = logger;
        _configLoader = new AppConfigLoader();

        InitializeComponent();
        DataContext = _config;
        SaveStatusTextBlock.Text = "Aenderungen werden automatisch gespeichert.";
    }

    private void PersistConfigurationOnChange(object sender, RoutedEventArgs e)
    {
        if (sender is DependencyObject dependencyObject && Validation.GetHasError(dependencyObject))
        {
            SaveStatusTextBlock.Text = "Ungueltiger Wert. Bitte Eingabe pruefen.";
            return;
        }

        try
        {
            _configLoader.Save(_config);
            SaveStatusTextBlock.Text = $"Gespeichert: {DateTime.Now:HH:mm:ss}";
            _logger?.Info("Konfiguration gespeichert.");
        }
        catch (Exception exception)
        {
            SaveStatusTextBlock.Text = "Speichern fehlgeschlagen.";
            _logger?.Error($"Konfiguration konnte nicht gespeichert werden: {exception.Message}");
            MessageBox.Show(this, $"Konfiguration konnte nicht gespeichert werden:{Environment.NewLine}{exception.Message}", "Speicherfehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}


