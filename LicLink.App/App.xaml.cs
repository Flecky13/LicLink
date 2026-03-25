using System.Windows;
using LicLink.App.Services;
using LicLink.App.ViewModels;

namespace LicLink.App;

public partial class App : Application
{
    private FileLogger? _logger;

    protected override async void OnStartup(StartupEventArgs e)
    {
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
        base.OnExit(e);
    }
}
