using System.Windows;

namespace LicLink.App;

public partial class LicenseDeletionConfirmationWindow : Window
{
    public LicenseDeletionConfirmationWindow()
    {
        InitializeComponent();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
