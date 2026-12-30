using System.Windows;
using System.Windows.Controls;
using DBC.Parser.Gui.ViewModels.Dialogs;

namespace DBC.Parser.Gui.Views;

public partial class MessageTestTabView : UserControl
{
    public MessageTestTabView()
    {
        InitializeComponent();
    }

    private void SignalLink_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: TestSignalRowViewModel row })
            return;
        var test = (DataContext as MessageDialogViewModel)?.Test;
        test?.SelectSignal(row.Signal);
    }
}
