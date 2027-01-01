using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.Models;

namespace Project.DBC.Parser.Gui.Views;

public partial class GroupsCenterView : UserControl
{
    public GroupsCenterView()
    {
        InitializeComponent();
    }

    private void RemoveButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: GroupRowViewModel row })
            return;
        if (!UiDialogs.Confirm(row.Owner, $"Delete signal group '{row.Group.Name}'?"))
            return;
        row.Owner.RemoveSignalGroup(row.Group);
    }
}
