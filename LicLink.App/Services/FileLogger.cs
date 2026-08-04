using System.Globalization;
using System.IO;
using System.Linq;

namespace LicLink.App.Services;

public sealed class FileLogger
{
    private readonly string _logDirectory;

    public FileLogger(string logDirectory)
    {
        _logDirectory = logDirectory;
    }

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message) => Write("ERROR", message);

    public string GetLogFilePath()
    {
        Directory.CreateDirectory(_logDirectory);
        return Path.Combine(_logDirectory, $"LicLink_{DateTime.Today:yyyy-MM-dd}.log");
    }

    public string GetLatestLogFilePath()
    {
        Directory.CreateDirectory(_logDirectory);

        if (!Directory.Exists(_logDirectory))
        {
            return GetLogFilePath();
        }

        var logFiles = Directory.GetFiles(_logDirectory, "LicLink_*.log")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .ToArray();

        return logFiles.FirstOrDefault() ?? GetLogFilePath();
    }

    public IReadOnlyList<string> GetRecentLogEntries(int count)
    {
        var filePath = GetLatestLogFilePath();
        if (!File.Exists(filePath))
        {
            return Array.Empty<string>();
        }

        var lines = File.ReadAllLines(filePath)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToArray();

        if (count <= 0 || lines.Length <= count)
        {
            return lines;
        }

        return lines.Skip(lines.Length - count).ToArray();
    }

    private void Write(string level, string message)
    {
        try
        {
            Directory.CreateDirectory(_logDirectory);
            var filePath = GetLogFilePath();
            var line = $"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}] {level} {message}{Environment.NewLine}";
            File.AppendAllText(filePath, line);
        }
        catch
        {
        }
    }
}
