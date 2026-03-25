namespace LicLink.App.Models;

public sealed class AppConfig
{
    public ConfigSection Configs { get; init; } = new();
    public LicenseSection License { get; init; } = new();
    public WebsiteSection Website { get; init; } = new();
    public NetworkSection Network { get; init; } = new();
    public BacnetSection Bacnet { get; init; } = new();
    public UncSection Unc { get; init; } = new();
    public DefaultSection Defaults { get; init; } = new();
}

public sealed class ConfigSection
{
    public bool RunAsAdministrator { get; init; }
    public string LogDirectory { get; init; } = @"C:\Temp\AcadTools\LicLink";
}

public sealed class LicenseSection
{
    public string CsvFile { get; init; } = @"data\license.csv";
    public string LicFileDirectory { get; init; } = @"C:\ProgramData\Siemens\LMS\Server Certificates";
    public int MaxLicenseNumber { get; init; } = 20;
    public string LmuToolPath { get; init; } = "lmutool.exe";
}

public sealed class WebsiteSection
{
    public bool Enabled { get; init; }
    public string Url { get; init; } = string.Empty;
    public string WindowSize { get; init; } = "700,800";
}

public sealed class NetworkSection
{
    public bool Enabled { get; init; } = true;
    public string AdapterName { get; init; } = "Ethernet";
    public string ValidIp { get; init; } = "192.168.1.0/24";
    public int ValidIpExtract { get; init; }
}

public sealed class BacnetSection
{
    public bool Enabled { get; init; }
    public int Udp1 { get; init; } = 47808;
    public int Udp2 { get; init; } = 47809;
    public string ProjectName { get; init; } = "CC";
    public string ControlFile { get; init; } = @"data\ChangeBACnetDriver.ctl";
    public string WccoactrlCommand { get; init; } = "Wccoactrl";
}

public sealed class UncSection
{
    public bool Enabled { get; init; }
    public string Path { get; init; } = string.Empty;
    public string DriveLetter { get; init; } = "T";
    public string DefaultUserName { get; init; } = string.Empty;
}

public sealed class DefaultSection
{
    public string AdapterName { get; init; } = "Ethernet";
    public int Instance { get; init; } = 199;
    public int Udp1 { get; init; } = 47808;
    public int Udp2 { get; init; } = 47809;
}
