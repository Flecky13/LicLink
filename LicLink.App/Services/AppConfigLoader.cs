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
        EnsureConfigExists(baseDirectory);

        var json = File.ReadAllText(GetConfigPath());
        return JsonSerializer.Deserialize<AppConfig>(json, SerializerOptions) ?? new AppConfig();
    }

    public void Save(AppConfig config)
    {
        var configPath = GetConfigPath();
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);

        var json = JsonSerializer.Serialize(config, SerializerOptions);
        File.WriteAllText(configPath, json);
    }

    public string GetConfigPath()
    {
        var appDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LicLink");
        return Path.Combine(appDataDirectory, "appsettings.json");
    }

    private void EnsureConfigExists(string baseDirectory)
    {
        var configPath = GetConfigPath();
        if (File.Exists(configPath))
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);

        var defaultConfigPath = Path.Combine(baseDirectory, "appsettings.json");
        if (File.Exists(defaultConfigPath))
        {
            File.Copy(defaultConfigPath, configPath, overwrite: false);
            return;
        }

        Save(new AppConfig());
    }
}
