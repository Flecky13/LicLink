using System.Diagnostics;
using System.IO;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class SimulationService
{
    private readonly AppConfig _config;

    public SimulationService(AppConfig config)
    {
        _config = config;
    }

    public OperationResult Start()
    {
        if (!_config.Website.Enabled)
        {
            return OperationResult.Failure("Simulation ist deaktiviert.");
        }

        var chromePath = new[]
        {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
        }.FirstOrDefault(File.Exists);

        if (chromePath is null)
        {
            return OperationResult.Failure("Chrome wurde nicht gefunden.");
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = chromePath,
            Arguments = $"--user-data-dir=C:\\Temp\\OpenhabSimulation --window-size={_config.Website.WindowSize} --window-position=380,140 --app=\"{_config.Website.Url}\"",
            UseShellExecute = true
        });

        return OperationResult.Success("Simulation gestartet.");
    }
}

