using System.Windows;
using System.Threading;
using LicLink.App.Services;
using LicLink.App.ViewModels;

namespace LicLink.App;

public partial class App : Application
{
    private const string SingleInstanceMutexName = "LicLink.App.SingleInstance";
    private const string ActivateEventName = "LicLink.App.ActivateExistingInstance";

    private FileLogger? _logger;
    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _activateEventRegistration;

    protected override async void OnStartup(StartupEventArgs e)
    {
        _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            TryActivateExistingInstance();
            Shutdown();
            return;
        }

        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
        _activateEventRegistration = ThreadPool.RegisterWaitForSingleObject(
            _activateEvent,
            (_, _) => Dispatcher.BeginInvoke(BringMainWindowToFront),
            state: null,
            Timeout.Infinite,
            executeOnlyOnce: false);

        base.OnStartup(e);

        var configLoader = new AppConfigLoader();
        var config = configLoader.Load(AppContext.BaseDirectory);
        _logger = new FileLogger(config.Configs.LogDirectory);
        _logger.Info("Programmstart.");

        var networkService = new NetworkService(config, _logger);
        var licenseService = new LicenseService(config, _logger);
        var simulationService = new SimulationService(config, _logger);
        var networkDriveService = new NetworkDriveService(config, _logger);
        var systemStateService = new SystemStateService(config, _logger);
        var bacnetService = new BacnetService(config, networkService, _logger);

        var viewModel = new MainViewModel(config, _logger, networkService, licenseService, simulationService, networkDriveService, bacnetService, systemStateService);
        var window = new MainWindow
        {
            DataContext = viewModel
        };

        MainWindow = window;
        window.Show();
        await viewModel.InitializeAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.Info($"Programmende. ExitCode={e.ApplicationExitCode}");

        _activateEventRegistration?.Unregister(null);
        _activateEventRegistration = null;
        _activateEvent?.Dispose();
        _activateEvent = null;

        if (_singleInstanceMutex is not null)
        {
            _singleInstanceMutex.ReleaseMutex();
            _singleInstanceMutex.Dispose();
            _singleInstanceMutex = null;
        }

        base.OnExit(e);
    }

    private static void TryActivateExistingInstance()
    {
        try
        {
            using var activateEvent = EventWaitHandle.OpenExisting(ActivateEventName);
            activateEvent.Set();
        }
        catch
        {
            // Existing instance might still be starting up or already shutting down.
        }
    }

    private void BringMainWindowToFront()
    {
        if (MainWindow is MainWindow mainWindow)
        {
            mainWindow.RestoreFromTray();
            return;
        }

        MainWindow?.Show();
        if (MainWindow is not null)
        {
            MainWindow.WindowState = WindowState.Normal;
            MainWindow.Activate();
        }
    }
}
