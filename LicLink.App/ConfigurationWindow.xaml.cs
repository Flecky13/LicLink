using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;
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
    private readonly LicenseService _licenseService;
    private readonly SystemStateService _systemStateService;
    private readonly string? _initialStatusMessage;

    public ConfigurationWindow(AppConfig config, FileLogger logger, BacnetService bacnetService, AdminPasswordService adminPasswordService, LicenseService licenseService, SystemStateService systemStateService, string? initialStatusMessage = null)
    {
        _config = config;
        _logger = logger;
        _bacnetService = bacnetService;
        _adminPasswordService = adminPasswordService;
        _licenseService = licenseService;
        _systemStateService = systemStateService;
        _initialStatusMessage = initialStatusMessage;
        _configLoader = new AppConfigLoader();

        InitializeComponent();
        DataContext = _config;
        SaveStatusTextBlock.Text = string.IsNullOrWhiteSpace(_initialStatusMessage)
            ? "Aenderungen werden automatisch gespeichert."
            : _initialStatusMessage;

        var isProjectServiceActive = _systemStateService.IsProjectServiceRunning();
        ResetBacnetDefaultsButton.IsEnabled = isProjectServiceActive;
    }

    public bool ReopenAfterLicenseActivation { get; private set; }
    public int? RequestedLicenseNumber { get; private set; }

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
        if (!_systemStateService.IsProjectServiceRunning())
        {
            SaveStatusTextBlock.Text = "BACnet-Defaults nur moeglich wenn Projektservice aktiv ist.";
            _logger?.Warn("BACnet-Defaults abgebrochen: Projektservice nicht aktiv.");
            return;
        }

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
        var dialog = new LicenseSelectionWindow(_config.License.MaxLicenseNumber)
        {
            Owner = this
        };

        if (dialog.ShowDialog() != true)
        {
            SaveStatusTextBlock.Text = "Lizenz setzen abgebrochen.";
            _logger?.Info("Lizenz setzen wurde abgebrochen.");
            return;
        }

        SaveStatusTextBlock.Text = "Lizenz wird aktiviert...";
        _logger?.Info($"Lizenz setzen gestartet. Ausgewaehlte Lizenznummer='{dialog.SelectedLicenseNumber}'.");

        RequestedLicenseNumber = dialog.SelectedLicenseNumber;
        ReopenAfterLicenseActivation = true;
        Close();
    }

    private void RemoveBrokenLicense_Click(object sender, RoutedEventArgs e)
    {
        var confirmationDialog = new LicenseDeletionConfirmationWindow
        {
            Owner = this
        };

        if (confirmationDialog.ShowDialog() != true)
        {
            SaveStatusTextBlock.Text = "Loeschen abgebrochen.";
            _logger?.Info("Fehl-Lizenzierung entfernen wurde abgebrochen.");
            return;
        }

        var result = _licenseService.RemoveBrokenLicenses();
        SaveStatusTextBlock.Text = result.Message;

        if (result.IsSuccess)
        {
            _logger?.Info($"Fehl-Lizenzierung entfernt: {result.Message}");
            return;
        }

        _logger?.Warn($"Fehl-Lizenzierung konnte nicht entfernt werden: {result.Message}");
        MessageBox.Show(this, result.Message, "Fehl-Lizenzierung entfernen", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void ImportLicenses_Click(object sender, RoutedEventArgs e)
    {
        var fileDialog = new OpenFileDialog
        {
            Title = "Lizenz-CSV auswaehlen",
            Filter = "CSV-Dateien (*.csv)|*.csv|Alle Dateien (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (fileDialog.ShowDialog(this) != true)
        {
            SaveStatusTextBlock.Text = "Import abgebrochen.";
            _logger?.Info("Lizenzimport abgebrochen.");
            return;
        }

        try
        {
            var targetCsvPath = ResolveConfiguredPath(_config.License.CsvFile);
            if (string.IsNullOrWhiteSpace(targetCsvPath))
            {
                SaveStatusTextBlock.Text = "Import fehlgeschlagen: License.CsvFile ist leer.";
                _logger?.Warn("Lizenzimport fehlgeschlagen: License.CsvFile ist leer.");
                return;
            }

            var targetDirectory = Path.GetDirectoryName(targetCsvPath);
            if (string.IsNullOrWhiteSpace(targetDirectory))
            {
                SaveStatusTextBlock.Text = "Import fehlgeschlagen: Zielpfad ist ungueltig.";
                _logger?.Warn($"Lizenzimport fehlgeschlagen: Zielpfad ungueltig ('{targetCsvPath}').");
                return;
            }

            Directory.CreateDirectory(targetDirectory);
            File.Copy(fileDialog.FileName, targetCsvPath, overwrite: true);

            var maxLicenseNumber = File.ReadLines(targetCsvPath)
                .Count(line => !string.IsNullOrWhiteSpace(line));

            _config.License.MaxLicenseNumber = maxLicenseNumber;
            _configLoader.Save(_config);
            MaxLicenseNumberTextBox.Text = maxLicenseNumber.ToString();

            SaveStatusTextBlock.Text = $"Lizenzdatei importiert. Max License Number = {maxLicenseNumber}";
            _logger?.Info($"Lizenzdatei importiert. Quelle='{fileDialog.FileName}', Ziel='{targetCsvPath}', MaxLicenseNumber={maxLicenseNumber}.");
            MessageBox.Show(this, $"Es sind jetzt {maxLicenseNumber} Lizenzen vorhanden.", "Lizenzen Importieren", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception)
        {
            SaveStatusTextBlock.Text = "Import fehlgeschlagen.";
            _logger?.Error($"Lizenzimport fehlgeschlagen: {exception.Message}");
            MessageBox.Show(this, $"Lizenzimport fehlgeschlagen:{Environment.NewLine}{exception.Message}", "Lizenzen Importieren", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string ResolveConfiguredPath(string configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return string.Empty;
        }

        var expandedPath = Environment.ExpandEnvironmentVariables(configuredPath.Trim());

        return Path.IsPathRooted(expandedPath)
            ? Path.GetFullPath(expandedPath)
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, expandedPath));
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
