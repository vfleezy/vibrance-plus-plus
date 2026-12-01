using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VibrancePlusPlus.Domain.Display;
using VibrancePlusPlus.Localisation;
using VibrancePlusPlus.Presentation.Shell;

namespace VibrancePlusPlus.Presentation.Monitors;

public partial class ManageView : UserControl
{
    public ManageView() => InitializeComponent();

    private void OnDisplayRightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Button { DataContext: MonitorProfile profile }) return;
        if (DataContext is not ShellViewModel shell) return;

        shell.Displays.Selected = profile;

        var menu = new ContextMenu
        {
            FlowDirection = shell.MirrorLayout,
            PlacementTarget = (UIElement)sender,
        };

        var only = new MenuItem
        {
            Header = StringLibrary.Current.Format("MonitorOnly", profile.Name),
        };

        only.Click += (_, _) => shell.Displays.CustomiseOnly(profile);

        var toggle = new MenuItem
        {
            Header = StringLibrary.Current[profile.Enabled ? "MonitorDisable" : "MonitorEnable"],
        };

        toggle.Click += (_, _) => shell.Displays.Toggle(profile);

        var everything = new MenuItem
        {
            Header = StringLibrary.Current["MonitorEnableAll"],
        };

        everything.Click += (_, _) => shell.Displays.EnableAll();

        menu.Items.Add(only);
        menu.Items.Add(new Separator());
        menu.Items.Add(toggle);
        menu.Items.Add(everything);
        menu.IsOpen = true;

        e.Handled = true;
    }
}
