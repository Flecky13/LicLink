using System.Diagnostics;
using System.IO;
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

        var csvPath = ResolvePath(_config.License.CsvFile);
        if (!File.Exists(csvPath))
        {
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
        var csvPath = ResolvePath(_config.License.CsvFile);
        if (!File.Exists(csvPath))
        {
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
        var ids = GetActivationIdsForConnectionId(connectionId);
        if (ids.Count == 0)
        {
            return OperationResult.Failure($"Keine Activation IDs fuer Verbindungs-ID {connectionId} gefunden.");
        }

        return await ExecuteLmuAsync("/A:", ids, cancellationToken);
    }

    public Task<OperationResult> DeactivateAsync(CancellationToken cancellationToken)
    {
        var ids = GetActiveIds();
        if (ids.Count == 0)
        {
            return Task.FromResult(OperationResult.Failure("Keine aktive Lizenz gefunden."));
        }

        return ExecuteLmuAsync("/RA:", ids, cancellationToken);
    }

    private async Task<OperationResult> ExecuteLmuAsync(string operation, IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        if (_config.Configs.RunAsAdministrator)
        {
            _logger.Warn("RunAsAdministrator ist gesetzt. Die C#-Version erwartet dafuer einen bereits elevated gestarteten Prozess.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = _config.License.LmuToolPath,
            Arguments = $"{operation}{string.Join(",", ids)} /M:T",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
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

    private IReadOnlyList<string> GetInstalledLicenseFiles()
    {
        if (!Directory.Exists(_config.License.LicFileDirectory))
        {
            return Array.Empty<string>();
        }

        return Directory.GetFiles(_config.License.LicFileDirectory, "*-ONLINE.lic", SearchOption.TopDirectoryOnly);
    }

    private static string ResolvePath(string path)
    {
        return Path.IsPathRooted(path)
            ? path
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path));
    }
}
