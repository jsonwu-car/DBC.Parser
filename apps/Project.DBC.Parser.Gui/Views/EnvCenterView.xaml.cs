using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.Models;

namespace Project.DBC.Parser.Gui.Views;

public partial class EnvCenterView : UserControl
{
    public EnvCenterView()
    {
        InitializeComponent();
    }

    private void RemoveButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: EnvRowViewModel row })
            return;
        if (!UiDialogs.Confirm(row.Owner, $"Delete environment variable '{row.Environment.Name}'?"))
            return;
        row.Owner.RemoveEnvironment(row.Environment);
    }
}
