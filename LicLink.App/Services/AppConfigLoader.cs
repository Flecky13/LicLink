using System.IO;
using System.Text.Json;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class AppConfigLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public AppConfig Load(string baseDirectory)
    {
        var appDataConfigPath = GetConfigPath();
        MigrateUserConfigToMachineScope();
        var defaultConfigPath = Path.Combine(baseDirectory, "appsettings.json");

        string json;
        if (File.Exists(appDataConfigPath))
        {
            json = File.ReadAllText(appDataConfigPath);
        }
        else if (File.Exists(defaultConfigPath))
        {
            json = File.ReadAllText(defaultConfigPath);
        }
        else
        {
            json = "{}";
        }

        var loadedConfig = JsonSerializer.Deserialize<AppConfig>(json, SerializerOptions) ?? new AppConfig();
        return ApplyDefaults(loadedConfig);
    }

    public void Save(AppConfig config)
    {
        var configPath = GetConfigPath();
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);

        var json = JsonSerializer.Serialize(config, SerializerOptions);
        File.WriteAllText(configPath, json);

        var baseDirectoryConfigPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!string.Equals(configPath, baseDirectoryConfigPath, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(baseDirectoryConfigPath)!);
                File.WriteAllText(baseDirectoryConfigPath, json);
            }
            catch
            {
            }
        }
    }

    public string GetConfigPath()
    {
        var appDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "LicLink");
        return Path.Combine(appDataDirectory, "appsettings.json");
    }

    private static string GetLegacyUserConfigPath()
    {
        var appDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LicLink");
        return Path.Combine(appDataDirectory, "appsettings.json");
    }

    private void MigrateUserConfigToMachineScope()
    {
        var machineConfigPath = GetConfigPath();
        if (File.Exists(machineConfigPath))
        {
            return;
        }

        var legacyUserConfigPath = GetLegacyUserConfigPath();
        if (!File.Exists(legacyUserConfigPath))
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(machineConfigPath)!);
            File.Copy(legacyUserConfigPath, machineConfigPath, overwrite: false);
        }
        catch
        {
            // Migration is best effort and must not block app startup.
        }
    }

    private static AppConfig ApplyDefaults(AppConfig config)
    {
        config.Configs ??= new ConfigSection();
        config.License ??= new LicenseSection();
        config.Website ??= new WebsiteSection();
        config.Network ??= new NetworkSection();
        config.Bacnet ??= new BacnetSection();
        config.Unc ??= new UncSection();
        config.Defaults ??= new DefaultSection();
        return config;
    }
}
