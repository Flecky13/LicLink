namespace LicLink.App.Models;

public sealed class DashboardState
{
    public string AdapterName { get; init; } = "-";
    public string AdapterStatus { get; init; } = "Nicht gefunden";
    public string IpAddress { get; init; } = "-";
    public string ConnectionId { get; init; } = "-";
    public bool IsConnected { get; init; }
    public bool HasValidIp { get; init; }
}
