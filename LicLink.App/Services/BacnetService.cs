using System.Diagnostics;
using System.IO;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class BacnetService
{
    private readonly AppConfig _config;
    private readonly NetworkService _networkService;

    public BacnetService(AppConfig config, NetworkService networkService)
    {
        _config = config;
        _networkService = networkService;
    }

    public async Task<OperationResult> ApplyAsync(string connectionId, CancellationToken cancellationToken)
    {
        if (!int.TryParse(connectionId, out var numericConnectionId))
        {
            return OperationResult.Failure("Ungueltige Verbindungs-ID.");
        }

        return await ExecuteForAdapterAsync(_config.Network.AdapterName, numericConnectionId, _config.Bacnet.Udp1, _config.Bacnet.Udp2, cancellationToken);
    }

    public async Task<OperationResult> ResetToDefaultAsync(CancellationToken cancellationToken)
    {
        return await ExecuteForAdapterAsync(_config.Defaults.AdapterName, _config.Defaults.Instance - 100, _config.Defaults.Udp1, _config.Defaults.Udp2, cancellationToken);
    }

    private async Task<OperationResult> ExecuteForAdapterAsync(string adapterName, int baseId, int udp1, int udp2, CancellationToken cancellationToken)
    {
        var adapterGuid = _networkService.TryGetAdapterGuid(adapterName);
        var ipAddress = _networkService.GetIpv4Address(adapterName);
        if (string.IsNullOrWhiteSpace(adapterGuid) || string.IsNullOrWhiteSpace(ipAddress))
        {
            return OperationResult.Failure("Adapter fuer BACnet nicht verfuegbar.");
        }

        var controlFile = ResolvePath(_config.Bacnet.ControlFile);
        if (!File.Exists(controlFile))
        {
            return OperationResult.Failure($"CTL-Datei nicht gefunden: {controlFile}");
        }

        for (var index = 0; index < 2; index++)
        {
            var entry = index + 1;
            var routeId = entry * 100 + baseId;
            var udp = index == 0 ? udp1 : udp2;
            var result = await ExecuteAsync(controlFile, $"Desigo_CC_Server_{baseId}", routeId, entry, routeId, routeId, adapterGuid, ipAddress, udp, cancellationToken);
            if (!result.IsSuccess)
            {
                return result;
            }
        }

        return OperationResult.Success("BACnet-Einstellungen gesetzt.");
    }

    private async Task<OperationResult> ExecuteAsync(string controlFile, string deviceName, int instanceId, int entry, int networkNumber, int routingId, string adapterGuid, string ipAddress, int udp, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _config.Bacnet.WccoactrlCommand,
            Arguments = $"-currentproj -num 68 \"{controlFile}\" \"GmsBacnetDriver_1\" \"{deviceName}\" {instanceId} {entry} {networkNumber} {routingId} \"{adapterGuid}\" \"{ipAddress}\" \"{udp}\"",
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
                ? OperationResult.Success(string.IsNullOrWhiteSpace(stdout) ? "Wccoactrl erfolgreich." : stdout.Trim())
                : OperationResult.Failure(string.IsNullOrWhiteSpace(stderr) ? "Wccoactrl fehlgeschlagen." : stderr.Trim());
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(exception.Message);
        }
    }

    private static string ResolvePath(string path)
    {
        return Path.IsPathRooted(path)
            ? path
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path));
    }
}
