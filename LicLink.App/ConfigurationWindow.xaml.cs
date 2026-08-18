using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;
using LicLink.App.Models;
using LicLink.App.Services;

namespace LicLink.App;

public partial class ConfigurationWindow : Window
{
    private static readonly JsonSerializerOptions BackupSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly AppConfig _config;
    private readonly AppConfigLoader _configLoader;
    private readonly FileLogger? _logger;
    private readonly BacnetService _bacnetService;
    private readonly AdminPasswordService _adminPasswordService;
    private readonly LicenseService _licenseService;
    private readonly SystemStateService _systemStateService;
    private readonly string? _initialStatusMessage;
    private bool _hasPendingConfigurationChange;
    private bool _isSynchronizingLightMode;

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
        Closing += ConfigurationWindow_Closing;
        DataContext = _config;
        SaveStatusTextBlock.Text = string.IsNullOrWhiteSpace(_initialStatusMessage)
            ? "Aenderungen werden automatisch gespeichert."
            : _initialStatusMessage;

        var isProjectServiceActive = _systemStateService.IsProjectServiceRunning();
        ResetBacnetDefaultsButton.IsEnabled = isProjectServiceActive;
        SyncCheckboxStatesFromConfig();
        UpdateAssignedVidDisplay();
        Loaded += (_, _) => _ = CheckForUpdatesAsync();
    }

    public bool ReopenAfterLicenseActivation { get; private set; }
    public int? RequestedLicenseNumber { get; private set; }

    private void PersistConfigurationOnChange(object sender, RoutedEventArgs e)
    {
        _hasPendingConfigurationChange = true;

        if (sender is DependencyObject dependencyObject && Validation.GetHasError(dependencyObject))
        {
            SaveStatusTextBlock.Text = "Ungueltiger Wert. Bitte Eingabe pruefen.";
            return;
        }

        try
        {
            _hasPendingConfigurationChange = false;
            _configLoader.Save(_config);
            SaveStatusTextBlock.Text = $"Gespeichert: {DateTime.Now:HH:mm:ss}";
            _logger?.Info("Konfiguration gespeichert.");
            UpdateAssignedVidDisplay();
        }
        catch (Exception exception)
        {
            SaveStatusTextBlock.Text = "Speichern fehlgeschlagen.";
            _logger?.Error($"Konfiguration konnte nicht gespeichert werden: {exception.Message}");
            MessageBox.Show(this, $"Konfiguration konnte nicht gespeichert werden:{Environment.NewLine}{exception.Message}", "Speicherfehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LightVersionCheckboxChanged(object sender, RoutedEventArgs e)
    {
        if (_isSynchronizingLightMode)
        {
            return;
        }

        try
        {
            _isSynchronizingLightMode = true;

            if (_config.Configs.LightVersion)
            {
                _config.Website.Enabled = false;
                _config.Bacnet.Enabled = false;
                _config.Unc.Enabled = false;
            }

            SyncCheckboxStatesFromConfig();
        }
        finally
        {
            _isSynchronizingLightMode = false;
        }

        PersistConfigurationOnChange(sender, e);
    }

    private void ActionTileCheckboxChanged(object sender, RoutedEventArgs e)
    {
        if (_isSynchronizingLightMode)
        {
            return;
        }

        try
        {
            _isSynchronizingLightMode = true;

            if (_config.Website.Enabled || _config.Bacnet.Enabled || _config.Unc.Enabled)
            {
                _config.Configs.LightVersion = false;
            }

            SyncCheckboxStatesFromConfig();
        }
        finally
        {
            _isSynchronizingLightMode = false;
        }

        PersistConfigurationOnChange(sender, e);
    }

    private void ConfigurationWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_hasPendingConfigurationChange)
        {
            return;
        }

        try
        {
            _configLoader.Save(_config);
            _logger?.Info("Konfiguration beim Schliessen gespeichert.");
        }
        catch (Exception exception)
        {
            _logger?.Error($"Konfiguration beim Schliessen konnte nicht gespeichert werden: {exception.Message}");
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
        UpdateAssignedVidDisplay();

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

    private void OpenLogFile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var logPath = _logger?.GetLatestLogFilePath();
            if (string.IsNullOrWhiteSpace(logPath))
            {
                logPath = ResolveConfiguredPath(_config.Configs.LogDirectory);
            }

            if (string.IsNullOrWhiteSpace(logPath))
            {
                SaveStatusTextBlock.Text = "Log-Datei konnte nicht geöffnet werden: kein Pfad konfiguriert.";
                _logger?.Warn("Log-Datei konnte nicht geöffnet werden: kein Pfad konfiguriert.");
                return;
            }

            var fullPath = Path.IsPathRooted(logPath)
                ? Path.GetFullPath(logPath)
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, logPath));

            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (!File.Exists(fullPath))
            {
                File.WriteAllText(fullPath, string.Empty);
            }

            Process.Start(new ProcessStartInfo { FileName = fullPath, UseShellExecute = true });
            SaveStatusTextBlock.Text = "Log-Datei wird geöffnet.";
            _logger?.Info($"Log-Datei geöffnet: '{fullPath}'.");
        }
        catch (Exception exception)
        {
            SaveStatusTextBlock.Text = "Log-Datei konnte nicht geöffnet werden.";
            _logger?.Error($"Log-Datei konnte nicht geöffnet werden: {exception.Message}");
            MessageBox.Show(this, $"Log-Datei konnte nicht geöffnet werden:{Environment.NewLine}{exception.Message}", "Log öffnen", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task CheckForUpdatesAsync()
    {
        try
        {
            var currentVersion = FileVersionInfo.GetVersionInfo(typeof(ConfigurationWindow).Assembly.Location).FileVersion ?? "0.0.0";
            CurrentVersionTextBlock.Text = currentVersion;

            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("LicLink-App");
            var response = await httpClient.GetStringAsync("https://api.github.com/repos/Flecky13/LicLink/releases/latest");
            var release = JsonSerializer.Deserialize<JsonElement>(response);
            var tagName = release.GetProperty("tag_name").GetString() ?? "";
            var downloadUrl = string.Empty;

            if (release.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString() ?? string.Empty;
                    if (name.Contains("setup", StringComparison.OrdinalIgnoreCase) || name.Contains("zip", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.GetProperty("browser_download_url").GetString() ?? string.Empty;
                        break;
                    }
                }
            }

            RemoteVersionTextBlock.Text = tagName;

            if (string.IsNullOrWhiteSpace(tagName) || string.IsNullOrWhiteSpace(downloadUrl))
            {
                DownloadUpdateButton.Visibility = Visibility.Collapsed;
                return;
            }

            var isNewer = CompareVersions(tagName, currentVersion);
            if (isNewer)
            {
                DownloadUpdateButton.Visibility = Visibility.Visible;
                DownloadUpdateButton.Tag = downloadUrl;
            }
            else
            {
                DownloadUpdateButton.Visibility = Visibility.Collapsed;
            }
        }
        catch (Exception exception)
        {
            RemoteVersionTextBlock.Text = "Fehler";
            _logger?.Warn($"Update-Prüfung fehlgeschlagen: {exception.Message}");
        }
    }

    private void DownloadUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (DownloadUpdateButton.Tag is string downloadUrl && !string.IsNullOrWhiteSpace(downloadUrl))
        {
            Process.Start(new ProcessStartInfo { FileName = downloadUrl, UseShellExecute = true });
            SaveStatusTextBlock.Text = "Download wird im Browser geöffnet.";
        }
    }

    private static bool CompareVersions(string remoteTag, string currentVersion)
    {
        try
        {
            var normalizedRemote = remoteTag.TrimStart('v', 'V');
            var normalizedCurrent = currentVersion.TrimStart('v', 'V');
            var remoteParts = normalizedRemote.Split('.', StringSplitOptions.RemoveEmptyEntries);
            var currentParts = normalizedCurrent.Split('.', StringSplitOptions.RemoveEmptyEntries);

            var length = Math.Max(remoteParts.Length, currentParts.Length);
            for (var index = 0; index < length; index++)
            {
                var remoteValue = index < remoteParts.Length && int.TryParse(remoteParts[index], out var remoteInt) ? remoteInt : 0;
                var currentValue = index < currentParts.Length && int.TryParse(currentParts[index], out var currentInt) ? currentInt : 0;

                if (remoteValue > currentValue)
                {
                    return true;
                }

                if (remoteValue < currentValue)
                {
                    return false;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    private void ExportSettings_Click(object sender, RoutedEventArgs e)
    {
        var saveDialog = new SaveFileDialog
        {
            Title = "Einstellungen exportieren",
            Filter = "JSON-Dateien (*.json)|*.json|Alle Dateien (*.*)|*.*",
            DefaultExt = ".json",
            AddExtension = true,
            FileName = $"LicLink-appsettings-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json"
        };

        if (saveDialog.ShowDialog(this) != true)
        {
            SaveStatusTextBlock.Text = "Backup abgebrochen.";
            _logger?.Info("Backup der Einstellungen abgebrochen.");
            return;
        }

        try
        {
            _configLoader.Save(_config);

            var sourceConfigPath = _configLoader.GetConfigPath();
            var targetDirectory = Path.GetDirectoryName(saveDialog.FileName);
            if (!string.IsNullOrWhiteSpace(targetDirectory))
            {
                Directory.CreateDirectory(targetDirectory);
            }

            File.Copy(sourceConfigPath, saveDialog.FileName, overwrite: true);

            SaveStatusTextBlock.Text = "Backup erfolgreich erstellt.";
            _logger?.Info($"Backup erstellt. Quelle='{sourceConfigPath}', Ziel='{saveDialog.FileName}'.");
            MessageBox.Show(this, "Backup wurde erfolgreich gespeichert.", "Backup", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception)
        {
            SaveStatusTextBlock.Text = "Backup fehlgeschlagen.";
            _logger?.Error($"Backup der Einstellungen fehlgeschlagen: {exception.Message}");
            MessageBox.Show(this, $"Backup fehlgeschlagen:{Environment.NewLine}{exception.Message}", "Backup", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ImportSettings_Click(object sender, RoutedEventArgs e)
    {
        var fileDialog = new OpenFileDialog
        {
            Title = "Einstellungen importieren",
            Filter = "JSON-Dateien (*.json)|*.json|Alle Dateien (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (fileDialog.ShowDialog(this) != true)
        {
            SaveStatusTextBlock.Text = "Restore abgebrochen.";
            _logger?.Info("Restore der Einstellungen abgebrochen.");
            return;
        }

        try
        {
            var json = File.ReadAllText(fileDialog.FileName);
            var importedConfig = JsonSerializer.Deserialize<AppConfig>(json, BackupSerializerOptions);
            if (importedConfig is null)
            {
                SaveStatusTextBlock.Text = "Restore fehlgeschlagen: Datei ungueltig.";
                _logger?.Warn($"Restore fehlgeschlagen: Datei konnte nicht deserialisiert werden ('{fileDialog.FileName}').");
                return;
            }

            ApplyImportedConfiguration(importedConfig);
            _configLoader.Save(_config);

            // Rebind, damit alle Felder sofort mit den importierten Werten sichtbar sind.
            DataContext = null;
            DataContext = _config;
            UpdateAssignedVidDisplay();

            SaveStatusTextBlock.Text = "Restore erfolgreich. Einstellungen wurden uebernommen.";
            _logger?.Info($"Restore erfolgreich aus '{fileDialog.FileName}'.");
            MessageBox.Show(this, "Einstellungen wurden erfolgreich importiert.", "Restore", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception)
        {
            SaveStatusTextBlock.Text = "Restore fehlgeschlagen.";
            _logger?.Error($"Restore der Einstellungen fehlgeschlagen: {exception.Message}");
            MessageBox.Show(this, $"Restore fehlgeschlagen:{Environment.NewLine}{exception.Message}", "Restore", MessageBoxButton.OK, MessageBoxImage.Error);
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

    private void UpdateAssignedVidDisplay()
    {
        var assignedVid = _licenseService.GetInstalledConnectionId();
        AssignedVidTextBlock.Text = string.IsNullOrWhiteSpace(assignedVid)
            ? "Keine vID zugewiesen"
            : assignedVid;
    }

    private void SyncCheckboxStatesFromConfig()
    {
        LightVersionCheckBox.IsChecked = _config.Configs.LightVersion;
        WebsiteEnabledCheckBox.IsChecked = _config.Website.Enabled;
        BacnetEnabledCheckBox.IsChecked = _config.Bacnet.Enabled;
        UncEnabledCheckBox.IsChecked = _config.Unc.Enabled;
    }

    private void ApplyImportedConfiguration(AppConfig importedConfig)
    {
        importedConfig.Configs ??= new ConfigSection();
        importedConfig.License ??= new LicenseSection();
        importedConfig.Website ??= new WebsiteSection();
        importedConfig.Network ??= new NetworkSection();
        importedConfig.Bacnet ??= new BacnetSection();
        importedConfig.Unc ??= new UncSection();
        importedConfig.Defaults ??= new DefaultSection();

        _config.Configs = importedConfig.Configs;
        _config.License = importedConfig.License;
        _config.Website = importedConfig.Website;
        _config.Network = importedConfig.Network;
        _config.Bacnet = importedConfig.Bacnet;
        _config.Unc = importedConfig.Unc;
        _config.Defaults = importedConfig.Defaults;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
