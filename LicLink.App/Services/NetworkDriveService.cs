using System.Diagnostics;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class NetworkDriveService
{
    private readonly AppConfig _config;

    public NetworkDriveService(AppConfig config)
    {
        _config = config;
    }

    public async Task<OperationResult> ConnectAsync(string userName, string password, CancellationToken cancellationToken)
    {
        if (!_config.Unc.Enabled)
        {
            return OperationResult.Failure("UNC-Verbindung ist deaktiviert.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return OperationResult.Failure("Kein Passwort angegeben.");
        }

        var command = $"New-PSDrive -Name {_config.Unc.DriveLetter} -PSProvider FileSystem -Root '{_config.Unc.Path}' -Credential (New-Object System.Management.Automation.PSCredential('{userName}', (ConvertTo-SecureString '{password}' -AsPlainText -Force))) -Persist";
        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{command}\"",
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

            return process.ExitCode == 0
                ? OperationResult.Success(string.IsNullOrWhiteSpace(stdout) ? "Netzlaufwerk verbunden." : stdout.Trim())
                : OperationResult.Failure(string.IsNullOrWhiteSpace(stderr) ? "Netzlaufwerk konnte nicht verbunden werden." : stderr.Trim());
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(exception.Message);
        }
    }
}
