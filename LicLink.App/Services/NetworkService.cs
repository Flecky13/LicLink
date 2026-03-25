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
                IsConnected = false
            };
        }

        var ipAddress = adapter.GetIPProperties().UnicastAddresses
            .FirstOrDefault(item => item.Address.AddressFamily == AddressFamily.InterNetwork)?
            .Address
            .ToString() ?? "-";

        return new DashboardState
        {
            AdapterName = adapter.Name,
            AdapterStatus = adapter.OperationalStatus.ToString(),
            IpAddress = ipAddress,
            ConnectionId = TryGetConnectionId(ipAddress),
            IsConnected = adapter.OperationalStatus == OperationalStatus.Up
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

    private string TryGetConnectionId(string ipAddress)
    {
        var parts = ipAddress.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 4 || !int.TryParse(parts[2], out var octet))
        {
            return "-";
        }

        return (octet - _config.Network.ValidIpExtract).ToString();
    }
}
