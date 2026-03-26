using System.Windows;
using LicLink.App.Services;

namespace LicLink.App;

public partial class AdminAccessWindow : Window
{
    private readonly AdminPasswordService _passwordService;

    public AdminAccessWindow(AdminPasswordService passwordService)
    {
        _passwordService = passwordService;
        InitializeComponent();
        ConfigureForCurrentState();
    }

    public bool RequiresPasswordChange => !_passwordService.HasStoredPassword();

    private void ConfigureForCurrentState()
    {
        if (RequiresPasswordChange)
        {
            IntroTextBlock.Text = "Beim ersten Oeffnen muss das Standardpasswort eingegeben und danach sofort ersetzt werden.";
            ChangePasswordPanel.Visibility = Visibility.Visible;
            ConfirmButton.Content = "Passwort setzen";
        }
        else
        {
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
            ErrorTextBlock.Text = "Das eingegebene Passwort ist nicht korrekt.";
            return;
        }

        if (!RequiresPasswordChange)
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
