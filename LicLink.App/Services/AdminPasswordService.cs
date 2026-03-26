using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LicLink.App.Services;

public sealed class AdminPasswordService
{
    private const string DefaultPasswordPart1 = "LicLink";
    private const string DefaultPasswordPart2 = "Admin";
    private readonly string _passwordFilePath;

    public AdminPasswordService()
    {
        var appDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LicLink");
        _passwordFilePath = Path.Combine(appDataDirectory, "admin.pwd");
    }

    public bool HasStoredPassword() => File.Exists(_passwordFilePath);

    public bool VerifyPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return false;
        }

        return string.Equals(password, GetCurrentPassword(), StringComparison.Ordinal);
    }

    public void SavePassword(string password)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_passwordFilePath)!);

        var plaintext = Encoding.UTF8.GetBytes(password);
        var protectedData = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(_passwordFilePath, protectedData);
    }

    public string GetCurrentPassword()
    {
        if (!HasStoredPassword())
        {
            return GetDefaultPassword();
        }

        try
        {
            var protectedData = File.ReadAllBytes(_passwordFilePath);
            var plaintext = ProtectedData.Unprotect(protectedData, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plaintext);
        }
        catch
        {
            return GetDefaultPassword();
        }
    }

    public static string GetDefaultPassword() => $"{DefaultPasswordPart1}{DefaultPasswordPart2}";
}
