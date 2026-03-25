using System.Windows;

namespace LicLink.App;

public partial class CredentialsWindow : Window
{
    public CredentialsWindow(string defaultUserName)
    {
        InitializeComponent();
        UserNameTextBox.Text = defaultUserName;
        UserNameTextBox.Focus();
    }

    public string UserName => UserNameTextBox.Text.Trim();
    public string Password => PasswordBox.Password;

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
