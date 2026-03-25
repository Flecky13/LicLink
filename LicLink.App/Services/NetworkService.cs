using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class NetworkService
{
    private readonly AppConfig _config;
    private readonly FileLogger _logger;

    public NetworkService(AppConfig config, FileLogger logger)
    {
        _config = config;
        _logger = logger;
    }

    public DashboardState GetDashboardState()
    {
        _logger.Info($"Netzwerkstatus lesen fuer Adapter '{_config.Network.AdapterName}' und Netz '{_config.Network.ValidNetwork}'.");

        var adapter = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(item => string.Equals(item.Name, _config.Network.AdapterName, StringComparison.OrdinalIgnoreCase));

        if (adapter is null)
        {
            _logger.Warn($"Konfigurierter Adapter '{_config.Network.AdapterName}' wurde nicht gefunden.");
            return new DashboardState
            {
                AdapterName = _config.Network.AdapterName,
                AdapterStatus = "Nicht gefunden",
                IpAddress = "-",
                ConnectionId = "-",
                IsConnected = false,
                HasValidIp = false
            };
        }

        if (adapter.OperationalStatus != OperationalStatus.Up)
        {
            _logger.Warn($"Adapter '{adapter.Name}' ist nicht aktiv. Status='{adapter.OperationalStatus}'.");
            return new DashboardState
            {
                AdapterName = adapter.Name,
                AdapterStatus = adapter.OperationalStatus.ToString(),
                IpAddress = "Kein Netzwerk",
                ConnectionId = "Kein ID",
                IsConnected = false,
                HasValidIp = false
            };
        }

        var ipAddress = adapter.GetIPProperties().UnicastAddresses
            .FirstOrDefault(item => item.Address.AddressFamily == AddressFamily.InterNetwork)?
            .Address
            .ToString() ?? "-";

        var hasValidIp = IsIpInConfiguredNetwork(ipAddress);
        var connectionId = hasValidIp ? TryGetConnectionId(ipAddress) : "-";

        _logger.Info($"Adapter '{adapter.Name}' gelesen. OperationalStatus='{adapter.OperationalStatus}', IP='{ipAddress}', HasValidIp={hasValidIp}, ConnectionId='{connectionId}'.");

        return new DashboardState
        {
            AdapterName = adapter.Name,
            AdapterStatus = adapter.OperationalStatus.ToString(),
            IpAddress = hasValidIp ? ipAddress : "no Valid IP",
            ConnectionId = connectionId,
            IsConnected = true,
            HasValidIp = hasValidIp
        };
    }

    public string? TryGetAdapterGuid(string adapterName)
    {
        var guid = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(item => string.Equals(item.Name, adapterName, StringComparison.OrdinalIgnoreCase))
            ?.Id;

        _logger.Info($"Adapter-GUID lookup fuer '{adapterName}': '{guid ?? "<leer>"}'.");
        return guid;
    }

    public string GetIpv4Address(string adapterName)
    {
        var ipAddress = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(item => string.Equals(item.Name, adapterName, StringComparison.OrdinalIgnoreCase))
            ?.GetIPProperties().UnicastAddresses
            .FirstOrDefault(item => item.Address.AddressFamily == AddressFamily.InterNetwork)?
            .Address
            .ToString() ?? string.Empty;

        _logger.Info($"IPv4 lookup fuer '{adapterName}': '{(string.IsNullOrWhiteSpace(ipAddress) ? "<leer>" : ipAddress)}'.");
        return ipAddress;
    }

    private bool IsIpInConfiguredNetwork(string ipAddress)
    {
        if (!IPAddress.TryParse(ipAddress, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
        {
            _logger.Warn($"IP-Pruefung fehlgeschlagen: '{ipAddress}' ist keine gueltige IPv4-Adresse.");
            return false;
        }

        var parts = _config.Network.ValidNetwork.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 ||
            !IPAddress.TryParse(parts[0], out var networkIp) ||
            networkIp.AddressFamily != AddressFamily.InterNetwork ||
            !int.TryParse(parts[1], out var prefixLength) ||
            prefixLength < 0 ||
            prefixLength > 32)
        {
            _logger.Warn($"ValidNetwork '{_config.Network.ValidNetwork}' ist ungueltig konfiguriert.");
            return false;
        }

        var ipBytes = ip.GetAddressBytes();
        var networkBytes = networkIp.GetAddressBytes();
        var fullBytes = prefixLength / 8;
        var remainingBits = prefixLength % 8;

        for (var index = 0; index < fullBytes; index++)
        {
            if (ipBytes[index] != networkBytes[index])
            {
                _logger.Warn($"IP '{ipAddress}' liegt nicht im konfigurierten Netz '{_config.Network.ValidNetwork}'.");
                return false;
            }
        }

        if (remainingBits == 0)
        {
            _logger.Info($"IP '{ipAddress}' liegt im konfigurierten Netz '{_config.Network.ValidNetwork}'.");
            return true;
        }

        var mask = (byte)~(255 >> remainingBits);
        var isInNetwork = (ipBytes[fullBytes] & mask) == (networkBytes[fullBytes] & mask);
        if (isInNetwork)
        {
            _logger.Info($"IP '{ipAddress}' liegt im konfigurierten Netz '{_config.Network.ValidNetwork}'.");
        }
        else
        {
            _logger.Warn($"IP '{ipAddress}' liegt nicht im konfigurierten Netz '{_config.Network.ValidNetwork}'.");
        }

        return isInNetwork;
    }

    private string TryGetConnectionId(string ipAddress)
    {
        var parts = ipAddress.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 4 || !int.TryParse(parts[2], out var octet))
        {
            _logger.Warn($"Verbindungs-ID konnte aus IP '{ipAddress}' nicht ermittelt werden.");
            return "-";
        }

        var connectionId = (octet - _config.Network.FirstAdress3Oct).ToString();
        _logger.Info($"Verbindungs-ID aus IP '{ipAddress}' berechnet: {octet} - {_config.Network.FirstAdress3Oct} = '{connectionId}'.");
        return connectionId;
    }
}
