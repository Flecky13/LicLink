using System.Windows;
using LicLink.App.Models;
using LicLink.App.Services;

namespace LicLink.App.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private enum RefreshOrigin
    {
        User,
        Initialization,
        Operation
    }

    private readonly FileLogger _logger;
    private readonly NetworkService _networkService;
    private readonly LicenseService _licenseService;
    private readonly SimulationService _simulationService;
    private readonly NetworkDriveService _networkDriveService;
    private readonly BacnetService _bacnetService;
    private readonly SystemStateService _systemStateService;
    private readonly AppConfig _config;
    private readonly AdminPasswordService _adminPasswordService;

    private string _adapterName = "-";
    private string _adapterStatus = "-";
    private string _ipAddress = "-";
    private string _connectionId = "-";
    private string _licenseStatus = "Keine Lizenz gefunden";
    private string _bacnetStatus = "Nicht verfuegbar";
    private string _operationStatus = "Bereit";
    private string _logPreviewText = string.Empty;
    private bool _isLogExpanded;
    private bool _isConnected;
    private bool _hasValidIp;
    private bool _licenseExists;
    private bool _isLicenseOk;
    private bool _hasLicenseForDifferentConnectionId;
    private bool _isProjectServiceActive;

    public MainViewModel(AppConfig config, FileLogger logger, NetworkService networkService, LicenseService licenseService, SimulationService simulationService, NetworkDriveService networkDriveService, BacnetService bacnetService, SystemStateService systemStateService)
    {
        _config = config;
        _logger = logger;
        _networkService = networkService;
        _licenseService = licenseService;
        _simulationService = simulationService;
        _networkDriveService = networkDriveService;
        _bacnetService = bacnetService;
        _systemStateService = systemStateService;
        _adminPasswordService = new AdminPasswordService();

        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(RefreshOrigin.User));
        ActivateLicenseCommand = new AsyncRelayCommand(ActivateLicenseAsync, () => (IsLightVersionActive || IsConnected) && !LicenseExists);
        DeactivateLicenseCommand = new AsyncRelayCommand(DeactivateLicenseAsync, () => LicenseExists);
        StartSimulationCommand = new RelayCommand(StartSimulation, () => !IsLightVersionActive && _config.Website.Enabled && IsConnected && HasValidIp);
        ConnectDriveCommand = new AsyncRelayCommand(ConnectDriveAsync, () => !IsLightVersionActive && _config.Unc.Enabled && IsConnected && HasValidIp);
        DisconnectDriveCommand = new AsyncRelayCommand(DisconnectDriveAsync, () => !IsLightVersionActive && _config.Unc.Enabled);
        ApplyBacnetCommand = new AsyncRelayCommand(ApplyBacnetAsync, () => !IsLightVersionActive && IsConnected && _config.Bacnet.Enabled && IsProjectServiceActive);
        ResetBacnetCommand = new AsyncRelayCommand(ResetBacnetAsync, () => !IsLightVersionActive && _config.Bacnet.Enabled && IsProjectServiceActive);
        OpenConfigurationCommand = new RelayCommand(OpenConfiguration);
    }

    public string AdapterName { get => _adapterName; private set => SetProperty(ref _adapterName, value); }
    public string AdapterStatus { get => _adapterStatus; private set => SetProperty(ref _adapterStatus, value); }
    public string IpAddress { get => _ipAddress; private set => SetProperty(ref _ipAddress, value); }
    public string ConnectionId { get => _connectionId; private set => SetProperty(ref _connectionId, value); }
    public string LicenseStatus { get => _licenseStatus; private set => SetProperty(ref _licenseStatus, value); }
    public string BacnetStatus { get => _bacnetStatus; private set => SetProperty(ref _bacnetStatus, value); }
    public string OperationStatus { get => _operationStatus; private set => SetProperty(ref _operationStatus, value); }
    public string LogPreviewText { get => _logPreviewText; private set => SetProperty(ref _logPreviewText, value); }
    public bool IsLogExpanded { get => _isLogExpanded; private set => SetProperty(ref _isLogExpanded, value); }
    public bool IsConnected { get => _isConnected; private set => SetProperty(ref _isConnected, value); }
    public bool HasValidIp { get => _hasValidIp; private set => SetProperty(ref _hasValidIp, value); }
    public bool LicenseExists { get => _licenseExists; private set => SetProperty(ref _licenseExists, value); }
    public bool IsLicenseOk { get => _isLicenseOk; private set => SetProperty(ref _isLicenseOk, value); }
    public bool HasLicenseForDifferentConnectionId { get => _hasLicenseForDifferentConnectionId; private set => SetProperty(ref _hasLicenseForDifferentConnectionId, value); }
    public bool IsProjectServiceActive { get => _isProjectServiceActive; private set => SetProperty(ref _isProjectServiceActive, value); }
    public bool IsLightVersionActive => _config.Configs.LightVersion;
    public bool IsLicenseAreaEnabled => true;
    public bool IsSimulationAreaEnabled => !IsLightVersionActive && _config.Website.Enabled;
    public bool IsBacnetAreaEnabled => !IsLightVersionActive && _config.Bacnet.Enabled;
    public bool IsUncAreaEnabled => !IsLightVersionActive && _config.Unc.Enabled;

    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand ActivateLicenseCommand { get; }
    public AsyncRelayCommand DeactivateLicenseCommand { get; }
    public RelayCommand StartSimulationCommand { get; }
    public AsyncRelayCommand ConnectDriveCommand { get; }
    public AsyncRelayCommand DisconnectDriveCommand { get; }
    public AsyncRelayCommand ApplyBacnetCommand { get; }
    public AsyncRelayCommand ResetBacnetCommand { get; }
    public RelayCommand OpenConfigurationCommand { get; }

    public async Task InitializeAsync()
    {
        _logger.Info("Initialisierung gestartet.");
        await RefreshAsync(RefreshOrigin.Initialization);
    }

    public Task RefreshOnMainWindowActivatedAsync()
    {
        return RefreshAsync(RefreshOrigin.Initialization, setStatusMessage: false);
    }

    public void ToggleLogPreview()
    {
        if (IsLogExpanded)
        {
            IsLogExpanded = false;
            LogPreviewText = string.Empty;
            return;
        }

        var entryCount = Math.Max(1, _config.Configs.LogEntryCount);
        var entries = _logger.GetRecentLogEntries(entryCount);
        LogPreviewText = entries.Count == 0
            ? "Keine Log-Einträge vorhanden."
            : string.Join(Environment.NewLine, entries);
        IsLogExpanded = true;
    }

    private Task RefreshAsync(RefreshOrigin origin, bool setStatusMessage = true)
    {
        if (origin == RefreshOrigin.User)
        {
            _logger.Info("Aktualisieren geklickt: Status wird neu eingelesen.");
        }
        else if (origin == RefreshOrigin.Initialization)
        {
            _logger.Info("Initialer Status wird eingelesen.");
        }
        else
        {
            _logger.Info("Status wird nach Operation neu eingelesen.");
        }

        var state = _networkService.GetDashboardState();
        var installedConnectionId = _licenseService.GetInstalledConnectionId();
        var licenseExists = _licenseService.LicenseExists();
        var bacnetAvailable = _systemStateService.IsProjectServiceRunning();

        AdapterName = state.AdapterName;
        AdapterStatus = state.AdapterStatus;
        IpAddress = state.IpAddress;
        ConnectionId = state.ConnectionId;
        IsConnected = state.IsConnected;
        HasValidIp = state.HasValidIp;
        LicenseExists = licenseExists;
        IsProjectServiceActive = bacnetAvailable;
        BacnetStatus = bacnetAvailable ? "Projektservice aktiv" : "Projektservice nicht aktiv";
        HasLicenseForDifferentConnectionId = licenseExists && !string.IsNullOrWhiteSpace(installedConnectionId) && installedConnectionId != ConnectionId;
        IsLicenseOk = licenseExists && !HasLicenseForDifferentConnectionId;

        if (!licenseExists)
        {
            LicenseStatus = "Keine Lizenz gefunden";
        }
        else if (!string.IsNullOrWhiteSpace(installedConnectionId) && installedConnectionId != ConnectionId)
        {
            LicenseStatus = $"Lizenz fuer vID {installedConnectionId} vorhanden";
        }
        else
        {
            LicenseStatus = "Lizenz vorhanden";
        }

        _logger.Info($"Refresh Ergebnis: Adapter='{AdapterName}', Status='{AdapterStatus}', IP='{IpAddress}', ConnectionId='{ConnectionId}', HasValidIp={HasValidIp}, LicenseExists={LicenseExists}, LicenseStatus='{LicenseStatus}', BacnetStatus='{BacnetStatus}'.");

        if (setStatusMessage)
        {
            OperationStatus = "Status aktualisiert";
        }

        RaisePropertyChanged(nameof(IsLightVersionActive));
        RaisePropertyChanged(nameof(IsLicenseAreaEnabled));
        RaisePropertyChanged(nameof(IsSimulationAreaEnabled));
        RaisePropertyChanged(nameof(IsBacnetAreaEnabled));
        RaisePropertyChanged(nameof(IsUncAreaEnabled));

        UpdateCommandStates();
        return Task.CompletedTask;
    }

    private async Task ActivateLicenseAsync()
    {
        if (IsLightVersionActive)
        {
            var selectionDialog = new LicenseSelectionWindow(_config.License.MaxLicenseNumber)
            {
                Owner = Application.Current.MainWindow
            };

            if (selectionDialog.ShowDialog() != true)
            {
                _logger.Info("Lizenz setzen im Light-Modus wurde abgebrochen.");
                OperationStatus = "Lizenz setzen abgebrochen";
                return;
            }

            _logger.Info($"Aktion gestartet: Lizenz setzen im Light-Modus. Lizenznummer='{selectionDialog.SelectedLicenseNumber}'.");
            await RunLmuOperationAsync("Lizenz wird aktiviert. Bitte warten...", () => _licenseService.ActivateAsync(selectionDialog.SelectedLicenseNumber.ToString(), CancellationToken.None));
            return;
        }

        _logger.Info($"Aktion gestartet: Lizenz aktivieren. ConnectionId='{ConnectionId}', Adapter='{AdapterName}', IP='{IpAddress}'.");
        await RunLmuOperationAsync("Lizenz wird aktiviert. Bitte warten...", () => _licenseService.ActivateAsync(ConnectionId, CancellationToken.None));
    }

    private async Task DeactivateLicenseAsync()
    {
        _logger.Info("Aktion gestartet: Lizenz deaktivieren.");
        await RunLmuOperationAsync("Lizenz wird deaktiviert. Bitte warten...", () => _licenseService.DeactivateAsync(CancellationToken.None));
    }

    private void StartSimulation()
    {
        _logger.Info($"Aktion gestartet: Simulation starten. Adapter='{AdapterName}', IP='{IpAddress}', HasValidIp={HasValidIp}.");
        ApplyOperationResult(_simulationService.Start());
    }

    private async Task ConnectDriveAsync()
    {
        _logger.Info($"Aktion gestartet: Netzlaufwerk verbinden. Adapter='{AdapterName}', IP='{IpAddress}', UNC='{_config.Unc.Path}', Laufwerk='{_config.Unc.DriveLetter}'.");

        var dialog = new CredentialsWindow(_config.Unc.DefaultUserName) { Owner = Application.Current.MainWindow };
        if (dialog.ShowDialog() != true)
        {
            _logger.Warn("Aktion abgebrochen: Netzlaufwerk verbinden wurde im Credentials-Dialog abgebrochen.");
            OperationStatus = "Verbindung abgebrochen";
            return;
        }

        _logger.Info($"Credentials erfasst fuer Benutzer '{dialog.UserName}'. Passwort wird nicht geloggt.");
        await RunOperationAsync(() => _networkDriveService.ConnectAsync(dialog.UserName, dialog.Password, CancellationToken.None));
    }

    private async Task DisconnectDriveAsync()
    {
        _logger.Info($"Aktion gestartet: Netzlaufwerk trennen. Adapter='{AdapterName}', IP='{IpAddress}', UNC='{_config.Unc.Path}', Laufwerk='{_config.Unc.DriveLetter}'.");
        await RunOperationAsync(() => _networkDriveService.DisconnectAsync(CancellationToken.None));
    }

    private async Task ApplyBacnetAsync()
    {
        _logger.Info($"Aktion gestartet: BACnet anwenden. ConnectionId='{ConnectionId}', Adapter='{AdapterName}', IP='{IpAddress}'.");
        await RunOperationAsync(() => _bacnetService.ApplyAsync(ConnectionId, CancellationToken.None));
    }

    private async Task ResetBacnetAsync()
    {
        _logger.Info("Aktion gestartet: BACnet auf Default setzen.");
        await RunOperationAsync(() => _bacnetService.ResetToDefaultAsync(CancellationToken.None));
    }

    private async void OpenConfiguration()
    {
        _logger.Info("Aktion gestartet: Konfigurationsseite oeffnen.");

        var mainWindow = Application.Current.MainWindow;

        var dialog = new AdminAccessWindow(_adminPasswordService)
        {
            Owner = mainWindow
        };

        if (dialog.ShowDialog() != true)
        {
            _logger.Warn("Konfigurationszugang abgebrochen oder Authentifizierung fehlgeschlagen.");
            OperationStatus = "Konfigurationszugang abgebrochen";
            return;
        }

        _logger.Info("Konfigurationszugang erfolgreich freigeschaltet.");
        OperationStatus = "Konfigurationsseite geoeffnet";

        string? configStatusMessage = null;

        try
        {
            mainWindow?.Hide();

            while (true)
            {
                var configurationWindow = new ConfigurationWindow(_config, _logger, _bacnetService, _adminPasswordService, _licenseService, _systemStateService, configStatusMessage)
                {
                    Owner = mainWindow
                };

                configStatusMessage = null;
                configurationWindow.ShowDialog();

                if (!configurationWindow.ReopenAfterLicenseActivation || configurationWindow.RequestedLicenseNumber is null)
                {
                    break;
                }

                var selectedLicenseNumber = configurationWindow.RequestedLicenseNumber.Value;
                var activationResult = await RunLmuOperationFromConfigurationAsync(selectedLicenseNumber, CancellationToken.None);
                configStatusMessage = activationResult.Message;

                if (activationResult.IsSuccess)
                {
                    _logger.Info($"Lizenz gesetzt aus Konfigurationsseite: {activationResult.Message}");
                }
                else
                {
                    _logger.Warn($"Lizenz setzen aus Konfigurationsseite fehlgeschlagen: {activationResult.Message}");
                }
            }

            RaisePropertyChanged(nameof(IsLightVersionActive));
            RaisePropertyChanged(nameof(IsLicenseAreaEnabled));
            RaisePropertyChanged(nameof(IsSimulationAreaEnabled));
            RaisePropertyChanged(nameof(IsBacnetAreaEnabled));
            RaisePropertyChanged(nameof(IsUncAreaEnabled));
            UpdateCommandStates();
        }
        finally
        {
            mainWindow?.Show();
            mainWindow?.Activate();
        }
    }

    private async Task<OperationResult> RunLmuOperationFromConfigurationAsync(int licenseNumber, CancellationToken cancellationToken)
    {
        var mainWindow = Application.Current.MainWindow;
        ProcessingWindow? progressWindow = null;

        try
        {
            mainWindow?.Hide();
            progressWindow = new ProcessingWindow("Lizenz wird aktiviert. Bitte warten...")
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            progressWindow.Show();
            await Task.Yield();

            return await _licenseService.ActivateAsync(licenseNumber.ToString(), cancellationToken);
        }
        finally
        {
            progressWindow?.Close();
            mainWindow?.Hide();
        }
    }

    private async Task RunOperationAsync(Func<Task<OperationResult>> operation)
    {
        OperationStatus = "Operation laeuft...";
        var result = await operation();
        ApplyOperationResult(result);
        await RefreshAsync(RefreshOrigin.Operation, setStatusMessage: false);
    }

    private async Task RunLmuOperationAsync(string progressMessage, Func<Task<OperationResult>> operation)
    {
        var mainWindow = Application.Current.MainWindow;
        ProcessingWindow? progressWindow = null;

        try
        {
            OperationStatus = "LMU-Befehl laeuft...";

            if (mainWindow is not null)
            {
                progressWindow = new ProcessingWindow(progressMessage);
                mainWindow.Hide();
                progressWindow.Show();
                await Task.Yield();
            }

            var result = await operation();
            ApplyOperationResult(result);
            await RefreshAsync(RefreshOrigin.Operation, setStatusMessage: false);
        }
        finally
        {
            progressWindow?.Close();

            if (mainWindow is not null)
            {
                mainWindow.Show();
                mainWindow.Activate();
            }
        }
    }

    private void ApplyOperationResult(OperationResult result)
    {
        OperationStatus = result.Message;
        if (result.IsSuccess)
        {
            _logger.Info($"Operation erfolgreich: {result.Message}");
        }
        else
        {
            _logger.Warn($"Operation fehlgeschlagen: {result.Message}");
        }
    }

    private void UpdateCommandStates()
    {
        RefreshCommand.NotifyCanExecuteChanged();
        ActivateLicenseCommand.NotifyCanExecuteChanged();
        DeactivateLicenseCommand.NotifyCanExecuteChanged();
        StartSimulationCommand.NotifyCanExecuteChanged();
        ConnectDriveCommand.NotifyCanExecuteChanged();
        DisconnectDriveCommand.NotifyCanExecuteChanged();
        ApplyBacnetCommand.NotifyCanExecuteChanged();
        ResetBacnetCommand.NotifyCanExecuteChanged();
        OpenConfigurationCommand.NotifyCanExecuteChanged();
    }
}
