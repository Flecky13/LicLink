using System.Windows;

namespace LicLink.App;

public partial class LicenseSelectionWindow : Window
{
    private readonly int _maxLicenseNumber;

    public LicenseSelectionWindow(int maxLicenseNumber)
    {
        _maxLicenseNumber = maxLicenseNumber;
        InitializeComponent();
        RangeTextBlock.Text = $"Zulaessiger Bereich: 1 bis {_maxLicenseNumber}";
        LicenseNumberTextBox.Text = "1";
        LicenseNumberTextBox.Focus();
        LicenseNumberTextBox.SelectAll();
    }

    public int SelectedLicenseNumber { get; private set; }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;

        if (!int.TryParse(LicenseNumberTextBox.Text.Trim(), out var licenseNumber))
        {
            ErrorTextBlock.Text = "Bitte eine gueltige Zahl eingeben.";
            return;
        }

        if (licenseNumber < 1 || licenseNumber > _maxLicenseNumber)
        {
            ErrorTextBlock.Text = $"Bitte eine Zahl zwischen 1 und {_maxLicenseNumber} eingeben.";
            return;
        }

        SelectedLicenseNumber = licenseNumber;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
