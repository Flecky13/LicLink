using System.Diagnostics;
using System.IO;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class BacnetService
{
    private readonly AppConfig _config;
    private readonly NetworkService _networkService;
    private readonly FileLogger _logger;

    public BacnetService(AppConfig config, NetworkService networkService, FileLogger logger)
    {
        _config = config;
        _networkService = networkService;
        _logger = logger;
    }

    public async Task<OperationResult> ApplyAsync(string connectionId, CancellationToken cancellationToken)
    {
        _logger.Info($"BACnet anwenden angefordert fuer ConnectionId='{connectionId}'.");

        if (!int.TryParse(connectionId, out var numericConnectionId))
        {
            _logger.Warn($"BACnet anwenden abgebrochen: ungueltige Verbindungs-ID '{connectionId}'.");
            return OperationResult.Failure("Ungueltige Verbindungs-ID.");
        }

        return await ExecuteForAdapterAsync(_config.Network.AdapterName, numericConnectionId, _config.Bacnet.Udp1, _config.Bacnet.Udp2, cancellationToken);
    }

    public async Task<OperationResult> ResetToDefaultAsync(CancellationToken cancellationToken)
    {
        _logger.Info("BACnet auf Default setzen angefordert.");
        return await ExecuteForAdapterAsync(_config.Defaults.AdapterName, _config.Defaults.Instance - 100, _config.Defaults.Udp1, _config.Defaults.Udp2, cancellationToken);
    }

    private async Task<OperationResult> ExecuteForAdapterAsync(string adapterName, int baseId, int udp1, int udp2, CancellationToken cancellationToken)
    {
        var adapterDiagnostics = _networkService.GetAdapterDiagnostics(adapterName);
        _logger.Info($"BACnet Adapter-Diagnose: {adapterDiagnostics}.");

        var adapterGuid = _networkService.TryGetAdapterGuid(adapterName);
        var ipAddress = _networkService.GetIpv4Address(adapterName);
        _logger.Info($"BACnet Parameter: Adapter='{adapterName}', BaseId={baseId}, UDP1={udp1}, UDP2={udp2}, AdapterGuid='{adapterGuid ?? "<leer>"}', IP='{(string.IsNullOrWhiteSpace(ipAddress) ? "<leer>" : ipAddress)}'.");

        if (string.IsNullOrWhiteSpace(adapterGuid) || string.IsNullOrWhiteSpace(ipAddress))
        {
            _logger.Warn("BACnet konnte nicht ausgefuehrt werden, weil Adapterdaten fehlen.");
            return OperationResult.Failure("Adapter fuer BACnet nicht verfuegbar.");
        }

        var controlFile = ResolvePath(_config.Bacnet.ControlFile);
        if (!File.Exists(controlFile))
        {
            _logger.Warn($"CTL-Datei nicht gefunden: {controlFile}");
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

        _logger.Info($"Wccoactrl Start: FileName='{startInfo.FileName}', Arguments='{startInfo.Arguments}'.");

        try
        {
            using var process = new Process { StartInfo = startInfo };
            process.Start();
            var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            _logger.Info($"Wccoactrl Rueckgabe: ExitCode={process.ExitCode}, StdOut='{stdout.Trim()}', StdErr='{stderr.Trim()}'.");

            return process.ExitCode == 0
                ? OperationResult.Success(string.IsNullOrWhiteSpace(stdout) ? "Wccoactrl erfolgreich." : stdout.Trim())
                : OperationResult.Failure(string.IsNullOrWhiteSpace(stderr) ? "Wccoactrl fehlgeschlagen." : stderr.Trim());
        }
        catch (Exception exception)
        {
            _logger.Error($"Wccoactrl fehlgeschlagen: {exception.Message}");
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
