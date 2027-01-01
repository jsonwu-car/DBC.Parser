using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class SignalReceiversTabView : UserControl
{
    public SignalReceiversTabView()
    {
        InitializeComponent();
    }

    private void ReceiverToggle_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NodeCheckViewModel node })
            node.Main.ToggleReceiver(node.Message, node.Signal, node.NodeName);
    }
}
