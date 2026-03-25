using System.Diagnostics;
using Microsoft.Win32;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class SystemStateService
{
    private readonly AppConfig _config;

    public SystemStateService(AppConfig config)
    {
        _config = config;
    }

    public bool IsProjectServiceRunning()
    {
        var projectName = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Siemens\Siemens_GMS", "GMSActiveProject", null) as string;
        if (string.IsNullOrWhiteSpace(projectName) || !string.Equals(projectName, _config.Bacnet.ProjectName, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return Process.GetProcessesByName($"GMS_WCCILpmon_{projectName}").Length > 0;
    }
}

