using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.Models;

namespace Project.DBC.Parser.Gui.Views;

public partial class NodesCenterView : UserControl
{
    public NodesCenterView()
    {
        InitializeComponent();
    }

    private void RemoveButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: NodeRowViewModel row })
            return;
        if (!UiDialogs.Confirm(row.Owner, $"Delete network node '{row.Node.Name}'? Sender references become Vector__XXX; receiver and transmitter references are removed."))
            return;
        row.Owner.RemoveNode(row.Node);
    }
}
