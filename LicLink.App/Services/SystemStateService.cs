using System.Diagnostics;
using Microsoft.Win32;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class SystemStateService
{
    private readonly AppConfig _config;
    private readonly FileLogger _logger;

    public SystemStateService(AppConfig config, FileLogger logger)
    {
        _config = config;
        _logger = logger;
    }

    public bool IsProjectServiceRunning()
    {
        var projectName = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Siemens\Siemens_GMS", "GMSActiveProject", null) as string;
        if (string.IsNullOrWhiteSpace(projectName) || !string.Equals(projectName, _config.Bacnet.ProjectName, StringComparison.OrdinalIgnoreCase))
        {
            _logger.Info($"Projektservice-Pruefung: Aktives Projekt='{projectName ?? "<leer>"}', erwartet='{_config.Bacnet.ProjectName}', Ergebnis=false.");
            return false;
        }

        var isRunning = Process.GetProcessesByName($"GMS_WCCILpmon_{projectName}").Length > 0;
        _logger.Info($"Projektservice-Pruefung: Aktives Projekt='{projectName}', Prozess aktiv={isRunning}.");
        return isRunning;
    }
}
