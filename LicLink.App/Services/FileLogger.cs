using System.Globalization;
using System.IO;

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

    private void Write(string level, string message)
    {
        try
        {
            Directory.CreateDirectory(_logDirectory);
            var filePath = Path.Combine(_logDirectory, $"LicLink_{DateTime.Today:yyyy-MM-dd}.log");
            var line = $"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}] {level} {message}{Environment.NewLine}";
            File.AppendAllText(filePath, line);
        }
        catch
        {
        }
    }
}
