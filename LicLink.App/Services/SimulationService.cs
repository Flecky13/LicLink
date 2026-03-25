using System.Diagnostics;
using System.IO;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class SimulationService
{
    private readonly AppConfig _config;
    private readonly FileLogger _logger;

    public SimulationService(AppConfig config, FileLogger logger)
    {
        _config = config;
        _logger = logger;
    }

    public OperationResult Start()
    {
        _logger.Info($"Simulation anfordern. Enabled={_config.Website.Enabled}, Url='{_config.Website.Url}', WindowSize='{_config.Website.WindowSize}'.");

        if (!_config.Website.Enabled)
        {
            _logger.Warn("Simulation ist deaktiviert.");
            return OperationResult.Failure("Simulation ist deaktiviert.");
        }

        var chromePath = new[]
        {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
        }.FirstOrDefault(File.Exists);

        if (chromePath is null)
        {
            _logger.Warn("Chrome wurde nicht gefunden.");
            return OperationResult.Failure("Chrome wurde nicht gefunden.");
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = chromePath,
            Arguments = $"--user-data-dir=C:\\Temp\\OpenhabSimulation --window-size={_config.Website.WindowSize} --window-position=380,140 --app=\"{_config.Website.Url}\"",
            UseShellExecute = true
        });

        _logger.Info($"Simulation gestartet ueber '{chromePath}'.");
        return OperationResult.Success("Simulation gestartet.");
    }
}

