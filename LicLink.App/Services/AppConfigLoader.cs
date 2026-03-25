using System.IO;
using System.Text.Json;
using LicLink.App.Models;

namespace LicLink.App.Services;

public sealed class AppConfigLoader
{
    public AppConfig Load(string baseDirectory)
    {
        var configPath = Path.Combine(baseDirectory, "appsettings.json");
        if (!File.Exists(configPath))
        {
            return new AppConfig();
        }

        var json = File.ReadAllText(configPath);
        return JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new AppConfig();
    }
}
