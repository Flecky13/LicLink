namespace LicLink.App.Models;

public sealed class AppConfig
{
    public ConfigSection Configs { get; set; } = new();
    public LicenseSection License { get; set; } = new();
    public WebsiteSection Website { get; set; } = new();
    public NetworkSection Network { get; set; } = new();
    public BacnetSection Bacnet { get; set; } = new();
    public UncSection Unc { get; set; } = new();
    public DefaultSection Defaults { get; set; } = new();
}

public sealed class ConfigSection
{
    public string LogDirectory { get; set; } = @"C:\Temp\AcadTools\LicLink";
    public int LogEntryCount { get; set; } = 10;
    public bool LightVersion { get; set; }
}

public sealed class LicenseSection
{
    public string CsvFile { get; set; } = @"data\license.csv";
    public string LicFileDirectory { get; set; } = @"C:\ProgramData\Siemens\LMS\Server Certificates";
    public int MaxLicenseNumber { get; set; } = 20;
    public string LmuToolPath { get; set; } = "lmutool.exe";
    public bool StartAsAdmin { get; set; }
}

public sealed class WebsiteSection
{
    public bool Enabled { get; set; }
    public string Url { get; set; } = string.Empty;
    public string WindowSize { get; set; } = "700,800";
}

public sealed class NetworkSection
{
    public string AdapterName { get; set; } = "Ethernet";
    public string ValidNetwork { get; set; } = "192.168.1.0/24";
    public int FirstAdress3Oct { get; set; }
}

public sealed class BacnetSection
{
    public bool Enabled { get; set; }
    public int Udp1 { get; set; } = 47808;
    public int Udp2 { get; set; } = 47809;
    public string ProjectName { get; set; } = "CC";
    public string ControlFile { get; set; } = @"data\ChangeBACnetDriver.ctl";
    public string WccoactrlCommand { get; set; } = "Wccoactrl";
}

public sealed class UncSection
{
    public bool Enabled { get; set; }
    public string Path { get; set; } = string.Empty;
    public string DriveLetter { get; set; } = "T";
    public string DefaultUserName { get; set; } = string.Empty;
}

public sealed class DefaultSection
{
    public string AdapterName { get; set; } = "Ethernet";
    public int Instance { get; set; } = 199;
    public int Udp1 { get; set; } = 47808;
    public int Udp2 { get; set; } = 47809;
}
