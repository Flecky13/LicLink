using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Security.Principal;
using System.Text.RegularExpressions;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class LicenseService
{
    private static readonly Regex ActiveIdRegex = new("-(act_[a-zA-Z0-9_]+)-ONLINE\\.lic$", RegexOptions.Compiled);
    private readonly AppConfig _config;
    private readonly FileLogger _logger;

    public LicenseService(AppConfig config, FileLogger logger)
    {
        _config = config;
        _logger = logger;
    }

    public bool LicenseExists() => GetInstalledLicenseFiles().Count > 0;

    public string? GetInstalledConnectionId()
    {
        var activeId = GetActiveIds().FirstOrDefault();
        if (string.IsNullOrWhiteSpace(activeId))
        {
            return null;
        }

        var csvPath = ResolveConfiguredPath(_config.License.CsvFile);
        if (!File.Exists(csvPath))
        {
            _logger.Warn($"Lizenz-CSV nicht gefunden. {BuildPathContext()}.");
            return null;
        }

        foreach (var line in File.ReadLines(csvPath))
        {
            var parts = line.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && parts.Skip(1).Any(item => string.Equals(item, activeId, StringComparison.OrdinalIgnoreCase)))
            {
                return parts[0];
            }
        }

        return null;
    }

    public IReadOnlyList<string> GetActivationIdsForConnectionId(string connectionId)
    {
        var csvPath = ResolveConfiguredPath(_config.License.CsvFile);
        if (!File.Exists(csvPath))
        {
            _logger.Warn($"Lizenz-CSV nicht gefunden. {BuildPathContext()}.");
            return Array.Empty<string>();
        }

        foreach (var line in File.ReadLines(csvPath))
        {
            var parts = line.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && string.Equals(parts[0], connectionId, StringComparison.OrdinalIgnoreCase))
            {
                return parts.Skip(1).ToArray();
            }
        }

        return Array.Empty<string>();
    }

    public IReadOnlyList<string> GetActiveIds()
    {
        return GetInstalledLicenseFiles()
            .Select(path => ActiveIdRegex.Match(Path.GetFileName(path)))
            .Where(match => match.Success)
            .Select(match => match.Groups[1].Value)
            .ToArray();
    }

    public async Task<OperationResult> ActivateAsync(string connectionId, CancellationToken cancellationToken)
    {
        _logger.Info($"Lizenz aktivieren gestartet. ConnectionId='{connectionId}'. {BuildPathContext()}.");

        var csvPath = ResolveConfiguredPath(_config.License.CsvFile);
        if (!File.Exists(csvPath))
        {
            _logger.Error($"CSV-Datei fuer Lizenzaktivierung nicht gefunden. {BuildPathContext()}.");
            return OperationResult.Failure($"CSV-Datei nicht gefunden: {csvPath}");
        }

        var ids = GetActivationIdsForConnectionId(connectionId);
        if (ids.Count == 0)
        {
            return OperationResult.Failure($"Keine Activation IDs fuer Verbindungs-ID {connectionId} in '{csvPath}' gefunden.");
        }

        var successfulActivations = 0;
        var failedActivationIds = new List<string>();

        for (var index = 0; index < ids.Count; index++)
        {
            var activationId = ids[index];
            _logger.Info($"Aktiviere Lizenz {index + 1} von {ids.Count} fuer vID '{connectionId}' mit ActivationId '{activationId}'.");

            var activationResult = await ExecuteLmuAsync("/A:", new[] { activationId }, cancellationToken);
            if (activationResult.IsSuccess)
            {
                successfulActivations++;
                _logger.Info($"Lizenz {index + 1} von {ids.Count} erfolgreich lizenziert (ActivationId '{activationId}').");
            }
            else
            {
                failedActivationIds.Add(activationId);
                _logger.Warn($"Lizenz {index + 1} von {ids.Count} fehlgeschlagen (ActivationId '{activationId}'): {activationResult.Message}");
            }
        }

        _logger.Info($"Lizenzaktivierung abgeschlossen fuer vID '{connectionId}': {successfulActivations} von {ids.Count} Lizenzen lizenziert.");

        if (successfulActivations == ids.Count)
        {
            return OperationResult.Success($"{successfulActivations} von {ids.Count} Lizenzen lizenziert.");
        }

        if (successfulActivations == 0)
        {
            return OperationResult.Failure($"0 von {ids.Count} Lizenzen lizenziert.");
        }

        return OperationResult.Failure(
            $"{successfulActivations} von {ids.Count} Lizenzen lizenziert. Fehlgeschlagene Activation IDs: {string.Join(", ", failedActivationIds)}.");
    }

    public Task<OperationResult> DeactivateAsync(CancellationToken cancellationToken)
    {
        _logger.Info($"Lizenz deaktivieren gestartet. {BuildPathContext()}.");

        var ids = GetActiveIds();
        if (ids.Count == 0)
        {
            return Task.FromResult(OperationResult.Failure("Keine aktive Lizenz gefunden."));
        }

        return ExecuteLmuAsync("/RA:", ids, cancellationToken);
    }

    public OperationResult RemoveBrokenLicenses()
    {
        var licenseFiles = GetInstalledLicenseFiles();
        if (licenseFiles.Count == 0)
        {
            _logger.Info($"Keine ONLINE-Lizenzdateien zum Loeschen gefunden. {BuildPathContext()}.");
            return OperationResult.Success("Keine ONLINE-Lizenzdateien gefunden.");
        }

        try
        {
            foreach (var licenseFile in licenseFiles)
            {
                File.Delete(licenseFile);
                _logger.Info($"ONLINE-Lizenzdatei geloescht: '{licenseFile}'.");
            }

            return OperationResult.Success($"{licenseFiles.Count} ONLINE-Lizenzdatei(en) geloescht.");
        }
        catch (Exception exception)
        {
            _logger.Error($"Loeschen der ONLINE-Lizenzdateien fehlgeschlagen: {exception.Message}");
            return OperationResult.Failure($"Loeschen fehlgeschlagen: {exception.Message}");
        }
    }

    private async Task<OperationResult> ExecuteLmuAsync(string operation, IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        var isElevated = IsRunningAsAdministrator();
        var startAsAdmin = _config.License.StartAsAdmin;
        _logger.Info($"LMU Start. LmuToolPath='{_config.License.LmuToolPath}', Operation='{operation}', IdCount={ids.Count}, IsElevated={isElevated}, StartAsAdmin={startAsAdmin}.");

        return startAsAdmin
            ? await ExecuteLmuElevatedAsync(operation, ids, cancellationToken)
            : await ExecuteLmuCurrentTokenAsync(operation, ids, cancellationToken);
    }

    private async Task<OperationResult> ExecuteLmuCurrentTokenAsync(string operation, IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {

        var startInfo = new ProcessStartInfo
        {
            FileName = _config.License.LmuToolPath,
            Arguments = $"{operation}{string.Join(",", ids)} /M:T",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using var process = new Process { StartInfo = startInfo };
            process.Start();
            var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            var combined = $"{stdout}{Environment.NewLine}{stderr}".Trim();
            _logger.Info($"LMU Output: {combined}");

            if (combined.Contains("Success", StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult.Success("Lizenzuebertragung erfolgreich.");
            }

            if (combined.Contains("Error", StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult.Failure("LMU meldet einen Fehler.");
            }

            return process.ExitCode == 0
                ? OperationResult.Success("LMU ausgefuehrt, Rueckgabe ohne eindeutigen Status.")
                : OperationResult.Failure($"LMU ExitCode {process.ExitCode}.");
        }
        catch (Exception exception)
        {
            _logger.Error($"LMU Ausfuehrung fehlgeschlagen: {exception.Message}");
            return OperationResult.Failure(exception.Message);
        }
    }

    private async Task<OperationResult> ExecuteLmuElevatedAsync(string operation, IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _config.License.LmuToolPath,
            Arguments = $"{operation}{string.Join(",", ids)} /M:T",
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using var process = new Process { StartInfo = startInfo };
            process.Start();
            await process.WaitForExitAsync(cancellationToken);

            _logger.Info($"LMU Elevated Rueckgabe: ExitCode={process.ExitCode}, StdOut='<nicht verfuegbar bei runas>', StdErr='<nicht verfuegbar bei runas>'.");

            return process.ExitCode == 0
                ? OperationResult.Success("Lizenzuebertragung erfolgreich (mit erhoehten Rechten).")
                : OperationResult.Failure($"LMU mit erhoehten Rechten fehlgeschlagen. ExitCode {process.ExitCode}.");
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
        {
            _logger.Warn("LMU runas wurde vom Benutzer abgebrochen (UAC abgelehnt).");
            return OperationResult.Failure("Administratorfreigabe wurde abgebrochen.");
        }
        catch (Exception exception)
        {
            _logger.Error($"LMU runas fehlgeschlagen: {exception.Message}");
            return OperationResult.Failure(exception.Message);
        }
    }

    private IReadOnlyList<string> GetInstalledLicenseFiles()
    {
        var resolvedLicenseDirectory = ResolveConfiguredPath(_config.License.LicFileDirectory);
        if (!Directory.Exists(resolvedLicenseDirectory))
        {
            _logger.Warn($"Lizenzordner nicht gefunden. {BuildPathContext()}.");
            return Array.Empty<string>();
        }

        return Directory.GetFiles(resolvedLicenseDirectory, "*-ONLINE.lic", SearchOption.TopDirectoryOnly);
    }

    private string BuildPathContext()
    {
        var resolvedCsvPath = ResolveConfiguredPath(_config.License.CsvFile);
        var resolvedLicenseDirectory = ResolveConfiguredPath(_config.License.LicFileDirectory);

        return $"CsvConfigured='{_config.License.CsvFile}', CsvResolved='{resolvedCsvPath}', LicenseDirConfigured='{_config.License.LicFileDirectory}', LicenseDirResolved='{resolvedLicenseDirectory}'";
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

    private static bool IsRunningAsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}
