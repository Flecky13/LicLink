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

        var adapter = FindAdapter(_config.Network.AdapterName);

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
        var adapter = FindAdapter(adapterName);
        var guid = NormalizeAdapterGuid(adapter?.Id);

        _logger.Info($"Adapter-GUID lookup fuer '{NormalizeAdapterName(adapterName)}': '{guid ?? "<leer>"}'.");
        return guid;
    }

    public string GetIpv4Address(string adapterName)
    {
        var adapter = FindAdapter(adapterName);
        var ipAddress = TryGetIpv4AddressFromAdapter(adapter);

        _logger.Info($"IPv4 lookup fuer '{NormalizeAdapterName(adapterName)}': '{(string.IsNullOrWhiteSpace(ipAddress) ? "<leer>" : ipAddress)}'.");
        return ipAddress;
    }

    public string GetAdapterDiagnostics(string adapterName)
    {
        var normalizedName = NormalizeAdapterName(adapterName);
        var adapter = FindAdapter(adapterName);
        if (adapter is null)
        {
            return $"Configured='{adapterName}', Normalized='{normalizedName}', Match='<kein Treffer>'";
        }

        var ipv4 = TryGetIpv4AddressFromAdapter(adapter);
        var guid = NormalizeAdapterGuid(adapter.Id);
        return $"Configured='{adapterName}', Normalized='{normalizedName}', MatchedName='{adapter.Name}', Description='{adapter.Description}', Id='{guid ?? "<leer>"}', Type='{adapter.NetworkInterfaceType}', Status='{adapter.OperationalStatus}', IPv4='{(string.IsNullOrWhiteSpace(ipv4) ? "<leer>" : ipv4)}'";
    }

    private NetworkInterface? FindAdapter(string configuredAdapterName)
    {
        var normalizedName = NormalizeAdapterName(configuredAdapterName);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return null;
        }

        var adapters = NetworkInterface.GetAllNetworkInterfaces();

        var adapter = adapters.FirstOrDefault(item => string.Equals(item.Name, normalizedName, StringComparison.OrdinalIgnoreCase));
        adapter ??= adapters.FirstOrDefault(item => string.Equals(item.Description, normalizedName, StringComparison.OrdinalIgnoreCase));
        adapter ??= adapters.FirstOrDefault(item => item.Name.Contains(normalizedName, StringComparison.OrdinalIgnoreCase));
        adapter ??= adapters.FirstOrDefault(item => item.Description.Contains(normalizedName, StringComparison.OrdinalIgnoreCase));

        if (adapter is null)
        {
            var knownAdapters = string.Join(", ", adapters.Select(item => item.Name));
            _logger.Warn($"Adapter '{normalizedName}' wurde nicht gefunden. Verfuegbare Adapternamen: {knownAdapters}.");
        }

        return adapter;
    }

    private static string NormalizeAdapterName(string adapterName)
    {
        if (string.IsNullOrWhiteSpace(adapterName))
        {
            return string.Empty;
        }

        var normalized = adapterName.Trim();
        if ((normalized.StartsWith('"') && normalized.EndsWith('"')) ||
            (normalized.StartsWith('\'') && normalized.EndsWith('\'')))
        {
            normalized = normalized[1..^1].Trim();
        }

        return normalized;
    }

    private static string TryGetIpv4AddressFromAdapter(NetworkInterface? adapter)
    {
        return adapter
            ?.GetIPProperties().UnicastAddresses
            .FirstOrDefault(item => item.Address.AddressFamily == AddressFamily.InterNetwork)?
            .Address
            .ToString() ?? string.Empty;
    }

    private static string? NormalizeAdapterGuid(string? guid)
    {
        if (string.IsNullOrWhiteSpace(guid))
        {
            return null;
        }

        var normalized = guid.Trim().Trim('{', '}');
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        return normalized;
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
