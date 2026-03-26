using System.Diagnostics;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class NetworkDriveService
{
    private readonly AppConfig _config;
    private readonly FileLogger _logger;

    public NetworkDriveService(AppConfig config, FileLogger logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<OperationResult> ConnectAsync(string userName, string password, CancellationToken cancellationToken)
    {
        if (!_config.Unc.Enabled)
        {
            _logger.Warn("UNC-Verbindung ist deaktiviert.");
            return OperationResult.Failure("UNC-Verbindung ist deaktiviert.");
        }

        if (string.IsNullOrWhiteSpace(_config.Unc.Path) || string.IsNullOrWhiteSpace(_config.Unc.DriveLetter))
        {
            _logger.Error($"Netzlaufwerk verbinden abgebrochen: Ungueltige UNC-Konfiguration. Path='{_config.Unc.Path}', DriveLetter='{_config.Unc.DriveLetter}'.");
            return OperationResult.Failure("UNC-Konfiguration ist unvollstaendig.");
        }

        if (string.IsNullOrWhiteSpace(userName))
        {
            _logger.Warn("Netzlaufwerk verbinden abgebrochen: Kein Benutzername angegeben.");
            return OperationResult.Failure("Kein Benutzername angegeben.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            _logger.Warn("Netzlaufwerk verbinden abgebrochen: Kein Passwort angegeben.");
            return OperationResult.Failure("Kein Passwort angegeben.");
        }

        var driveLetter = _config.Unc.DriveLetter.Trim().TrimEnd(':').ToUpperInvariant();
        var driveWithColon = $"{driveLetter}:";

        try
        {
            var result = await RunNetUseAsync(new[]
            {
                driveWithColon,
                _config.Unc.Path,
                password,
                $"/user:{userName}",
                "/persistent:yes"
            }, cancellationToken);

            var trimmedStdOut = result.stdout.Trim();
            var trimmedStdErr = result.stderr.Trim();
            _logger.Info($"Netzlaufwerk verbinden Rueckgabe: ExitCode={result.exitCode}, StdOut='{trimmedStdOut}', StdErr='{trimmedStdErr}'.");

            return result.exitCode == 0
                ? OperationResult.Success(GetWindowsResponseMessage(trimmedStdOut, trimmedStdErr, "Netzlaufwerk verbunden."))
                : OperationResult.Failure(GetWindowsResponseMessage(trimmedStdErr, trimmedStdOut, "Netzlaufwerk konnte nicht verbunden werden."));
        }
        catch (Exception exception)
        {
            var innerMessage = exception.InnerException?.Message ?? "-";
            _logger.Error($"Netzlaufwerk verbinden mit Exception fehlgeschlagen. ExceptionType='{exception.GetType().FullName}', Message='{exception.Message}', InnerException='{innerMessage}', StackTrace='{exception.StackTrace}', Path='{_config.Unc.Path}', DriveLetter='{driveLetter}', User='{userName}'.");
            return OperationResult.Failure(exception.Message);
        }
    }

    public async Task<OperationResult> DisconnectAsync(CancellationToken cancellationToken)
    {
        _logger.Info($"Netzlaufwerk trennen angefordert. Enabled={_config.Unc.Enabled}, Path='{_config.Unc.Path}', DriveLetter='{_config.Unc.DriveLetter}'.");

        if (!_config.Unc.Enabled)
        {
            _logger.Warn("UNC-Verbindung ist deaktiviert.");
            return OperationResult.Failure("UNC-Verbindung ist deaktiviert.");
        }

        if (string.IsNullOrWhiteSpace(_config.Unc.DriveLetter))
        {
            _logger.Error($"Netzlaufwerk trennen abgebrochen: Ungueltige UNC-Konfiguration. DriveLetter='{_config.Unc.DriveLetter}'.");
            return OperationResult.Failure("UNC-Konfiguration ist unvollstaendig.");
        }

        var driveLetter = _config.Unc.DriveLetter.Trim().TrimEnd(':').ToUpperInvariant();
        var driveWithColon = $"{driveLetter}:";

        try
        {
            var result = await RunNetUseAsync(new[] { driveWithColon, "/delete", "/y" }, cancellationToken);
            var trimmedStdOut = result.stdout.Trim();
            var trimmedStdErr = result.stderr.Trim();

            _logger.Info($"Netzlaufwerk trennen Rueckgabe: ExitCode={result.exitCode}, StdOut='{trimmedStdOut}', StdErr='{trimmedStdErr}'.");

            return result.exitCode == 0
                ? OperationResult.Success(GetWindowsResponseMessage(trimmedStdOut, trimmedStdErr, $"Netzlaufwerk {driveLetter}: wurde getrennt."))
                : OperationResult.Failure(GetWindowsResponseMessage(trimmedStdErr, trimmedStdOut, $"Laufwerk {driveLetter}: konnte nicht getrennt werden."));
        }
        catch (Exception exception)
        {
            var innerMessage = exception.InnerException?.Message ?? "-";
            _logger.Error($"Netzlaufwerk trennen mit Exception fehlgeschlagen. ExceptionType='{exception.GetType().FullName}', Message='{exception.Message}', InnerException='{innerMessage}', StackTrace='{exception.StackTrace}', DriveLetter='{driveLetter}'.");
            return OperationResult.Failure(exception.Message);
        }
    }

    private async Task<(int exitCode, string stdout, string stderr)> RunNetUseAsync(string[] arguments, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "net.exe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add("use");
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        process.Start();
        var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return (process.ExitCode, stdout, stderr);
    }

    private static string GetWindowsResponseMessage(string primaryMessage, string secondaryMessage, string fallbackMessage)
    {
        if (!string.IsNullOrWhiteSpace(primaryMessage))
        {
            return primaryMessage;
        }

        if (!string.IsNullOrWhiteSpace(secondaryMessage))
        {
            return secondaryMessage;
        }

        return fallbackMessage;
    }
}
