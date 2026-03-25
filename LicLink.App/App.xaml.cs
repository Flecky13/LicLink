using System.Windows;
using LicLink.App.Services;
using LicLink.App.ViewModels;

namespace LicLink.App;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var configLoader = new AppConfigLoader();
        var config = configLoader.Load(AppContext.BaseDirectory);
        var logger = new FileLogger(config.Configs.LogDirectory);
        var networkService = new NetworkService(config);
        var licenseService = new LicenseService(config, logger);
        var simulationService = new SimulationService(config);
        var networkDriveService = new NetworkDriveService(config);
        var systemStateService = new SystemStateService(config);
        var bacnetService = new BacnetService(config, networkService);

        var viewModel = new MainViewModel(config, logger, networkService, licenseService, simulationService, networkDriveService, bacnetService, systemStateService);
        var window = new MainWindow
        {
            DataContext = viewModel
        };

        MainWindow = window;
        window.Show();
        await viewModel.InitializeAsync();
    }
}
