using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LicLink.App.Services;

public sealed class AdminPasswordService
{
    private const string DefaultPasswordPart1 = "LicLink";
    private const string DefaultPasswordPart2 = "Admin";
    private readonly string _machinePasswordFilePath;
    private readonly string _userPasswordFilePath;

    public AdminPasswordService()
    {
        var machineAppDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "LicLink");
        _machinePasswordFilePath = Path.Combine(machineAppDataDirectory, "admin.pwd");

        var userAppDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LicLink");
        _userPasswordFilePath = Path.Combine(userAppDataDirectory, "admin.pwd");

        MigrateUserPasswordToMachineScope();
    }

    public bool HasStoredPassword() => File.Exists(_machinePasswordFilePath) || File.Exists(_userPasswordFilePath);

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
        var plaintext = Encoding.UTF8.GetBytes(password);
        var savedToMachineScope = TrySavePassword(_machinePasswordFilePath, plaintext, DataProtectionScope.LocalMachine);
        if (!savedToMachineScope)
        {
            throw new InvalidOperationException("Admin-Passwort konnte nicht im gemeinsamen Speicherbereich abgelegt werden.");
        }

        if (File.Exists(_userPasswordFilePath))
        {
            try
            {
                File.Delete(_userPasswordFilePath);
            }
            catch
            {
                // Legacy user-scoped file cleanup is best-effort only.
            }
        }
    }

    public string GetCurrentPassword()
    {
        if (!HasStoredPassword())
        {
            return GetDefaultPassword();
        }

        if (TryReadPassword(_machinePasswordFilePath, DataProtectionScope.LocalMachine, out var machinePassword))
        {
            return machinePassword;
        }

        if (TryReadPassword(_userPasswordFilePath, DataProtectionScope.CurrentUser, out var userPassword))
        {
            return userPassword;
        }

        return GetDefaultPassword();
    }

    private void MigrateUserPasswordToMachineScope()
    {
        if (File.Exists(_machinePasswordFilePath))
        {
            return;
        }

        if (!TryReadPassword(_userPasswordFilePath, DataProtectionScope.CurrentUser, out var legacyPassword))
        {
            return;
        }

        try
        {
            SavePassword(legacyPassword);
        }
        catch
        {
            // Migration should not block startup if shared storage is unavailable.
        }
    }

    private static bool TryReadPassword(string filePath, DataProtectionScope scope, out string password)
    {
        password = string.Empty;

        if (!File.Exists(filePath))
        {
            return false;
        }

        try
        {
            var protectedData = File.ReadAllBytes(filePath);
            var plaintext = ProtectedData.Unprotect(protectedData, null, scope);
            password = Encoding.UTF8.GetString(plaintext);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TrySavePassword(string filePath, byte[] plaintext, DataProtectionScope scope)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            var protectedData = ProtectedData.Protect(plaintext, null, scope);
            File.WriteAllBytes(filePath, protectedData);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string GetDefaultPassword() => $"{DefaultPasswordPart1}{DefaultPasswordPart2}";
}
