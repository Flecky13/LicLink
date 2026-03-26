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
    private readonly BacnetService _bacnetService;
    private readonly AdminPasswordService _adminPasswordService;

    public ConfigurationWindow(AppConfig config, FileLogger logger, BacnetService bacnetService, AdminPasswordService adminPasswordService)
    {
        _config = config;
        _logger = logger;
        _bacnetService = bacnetService;
        _adminPasswordService = adminPasswordService;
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

    private void ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AdminAccessWindow(_adminPasswordService, AdminAccessMode.ChangePassword)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            SaveStatusTextBlock.Text = "Admin-Passwort wurde geaendert.";
            _logger?.Info("Admin-Passwort wurde geaendert.");
        }
    }

    private async void ResetBacnetDefaults_Click(object sender, RoutedEventArgs e)
    {
        SaveStatusTextBlock.Text = "BACnet-Defaults werden gesetzt...";
        var result = await _bacnetService.ResetToDefaultAsync(CancellationToken.None);
        SaveStatusTextBlock.Text = result.Message;

        if (result.IsSuccess)
        {
            _logger?.Info($"BACnet-Defaults gesetzt: {result.Message}");
        }
        else
        {
            _logger?.Warn($"BACnet-Defaults fehlgeschlagen: {result.Message}");
        }
    }

    private void SetLicense_Click(object sender, RoutedEventArgs e)
    {
        SaveStatusTextBlock.Text = "Lizenz setzen ist noch nicht definiert.";
    }

    private void RemoveBrokenLicense_Click(object sender, RoutedEventArgs e)
    {
        SaveStatusTextBlock.Text = "Fehl-Lizenzierung entfernen ist noch nicht definiert.";
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

