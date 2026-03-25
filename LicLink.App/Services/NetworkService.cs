using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class NetworkService
{
    private readonly AppConfig _config;

    public NetworkService(AppConfig config)
    {
        _config = config;
    }

    public DashboardState GetDashboardState()
    {
        var adapter = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(item => string.Equals(item.Name, _config.Network.AdapterName, StringComparison.OrdinalIgnoreCase));

        if (adapter is null)
        {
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

        return new DashboardState
        {
            AdapterName = adapter.Name,
            AdapterStatus = adapter.OperationalStatus.ToString(),
            IpAddress = hasValidIp ? ipAddress : "no Valid IP",
            ConnectionId = hasValidIp ? TryGetConnectionId(ipAddress) : "-",
            IsConnected = true,
            HasValidIp = hasValidIp
        };
    }

    public string? TryGetAdapterGuid(string adapterName)
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(item => string.Equals(item.Name, adapterName, StringComparison.OrdinalIgnoreCase))
            ?.Id;
    }

    public string GetIpv4Address(string adapterName)
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(item => string.Equals(item.Name, adapterName, StringComparison.OrdinalIgnoreCase))
            ?.GetIPProperties().UnicastAddresses
            .FirstOrDefault(item => item.Address.AddressFamily == AddressFamily.InterNetwork)?
            .Address
            .ToString() ?? string.Empty;
    }

    private bool IsIpInConfiguredNetwork(string ipAddress)
    {
        if (!IPAddress.TryParse(ipAddress, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
        {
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
                return false;
            }
        }

        if (remainingBits == 0)
        {
            return true;
        }

        var mask = (byte)~(255 >> remainingBits);
        return (ipBytes[fullBytes] & mask) == (networkBytes[fullBytes] & mask);
    }

    private string TryGetConnectionId(string ipAddress)
    {
        var parts = ipAddress.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 4 || !int.TryParse(parts[2], out var octet))
        {
            return "-";
        }

        return (octet - _config.Network.FirstAdress3Oct).ToString();
    }
}
