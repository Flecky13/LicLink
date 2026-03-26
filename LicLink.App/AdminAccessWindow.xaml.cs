using System.Windows;
using LicLink.App.Services;

namespace LicLink.App;

public partial class AdminAccessWindow : Window
{
    private readonly AdminPasswordService _passwordService;
    private readonly AdminAccessMode _mode;

    public AdminAccessWindow(AdminPasswordService passwordService, AdminAccessMode mode = AdminAccessMode.Authenticate)
    {
        _passwordService = passwordService;
        _mode = mode;
        InitializeComponent();
        ConfigureForCurrentState();
    }

    public bool RequiresPasswordChange => _mode == AdminAccessMode.Authenticate && !_passwordService.HasStoredPassword();

    private void ConfigureForCurrentState()
    {
        Title = _mode == AdminAccessMode.ChangePassword ? "Passwort aendern" : "Konfiguration entsperren";

        if (_mode == AdminAccessMode.ChangePassword)
        {
            HeaderTextBlock.Text = "Admin-Passwort";
            CurrentPasswordLabel.Text = "Aktuelles Passwort";
            IntroTextBlock.Text = "Bitte aktuelles Passwort eingeben und danach ein neues Passwort setzen.";
            ChangePasswordPanel.Visibility = Visibility.Visible;
            ConfirmButton.Content = "Speichern";
        }
        else if (RequiresPasswordChange)
        {
            HeaderTextBlock.Text = "Admin-Zugang";
            CurrentPasswordLabel.Text = "Passwort";
            IntroTextBlock.Text = "Beim ersten Oeffnen muss das Standardpasswort eingegeben und danach sofort ersetzt werden.";
            ChangePasswordPanel.Visibility = Visibility.Visible;
            ConfirmButton.Content = "Passwort setzen";
        }
        else
        {
            HeaderTextBlock.Text = "Admin-Zugang";
            CurrentPasswordLabel.Text = "Passwort";
            IntroTextBlock.Text = "Bitte Admin-Passwort eingeben, um die Konfigurationsseite zu oeffnen.";
            ChangePasswordPanel.Visibility = Visibility.Collapsed;
            ConfirmButton.Content = "Oeffnen";
        }

        ErrorTextBlock.Text = string.Empty;
        CurrentPasswordBox.Focus();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;

        if (!_passwordService.VerifyPassword(CurrentPasswordBox.Password))
        {
            ErrorTextBlock.Text = _mode == AdminAccessMode.ChangePassword
                ? "Das aktuelle Passwort ist nicht korrekt."
                : "Das eingegebene Passwort ist nicht korrekt.";
            return;
        }

        if (_mode == AdminAccessMode.Authenticate && !RequiresPasswordChange)
        {
            DialogResult = true;
            return;
        }

        var newPassword = NewPasswordBox.Password;
        if (string.IsNullOrWhiteSpace(newPassword))
        {
            ErrorTextBlock.Text = "Das neue Passwort darf nicht leer sein.";
            return;
        }

        if (string.Equals(newPassword, AdminPasswordService.GetDefaultPassword(), StringComparison.Ordinal))
        {
            ErrorTextBlock.Text = "Das neue Passwort darf nicht dem Standardpasswort entsprechen.";
            return;
        }

        if (!string.Equals(newPassword, ConfirmPasswordBox.Password, StringComparison.Ordinal))
        {
            ErrorTextBlock.Text = "Die Passwortbestaetigung stimmt nicht ueberein.";
            return;
        }

        _passwordService.SavePassword(newPassword);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}

public enum AdminAccessMode
{
    Authenticate,
    ChangePassword
}
