using System.Windows;

namespace LicLink.App;

public partial class ProcessingWindow : Window
{
    public ProcessingWindow(string message)
    {
        InitializeComponent();
        MessageTextBlock.Text = message;
    }
}
