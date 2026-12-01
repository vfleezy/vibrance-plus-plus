using System.Windows;

namespace VibrancePlusPlus.Presentation.Updates;

public partial class UpdateWindow : Window
{
    public UpdateWindow(string version)
    {
        InitializeComponent();

        HeadlineText.Text = "Updating Vibrance Plus Plus to version " + version;
    }
}
