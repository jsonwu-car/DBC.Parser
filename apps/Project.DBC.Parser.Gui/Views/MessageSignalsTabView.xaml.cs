using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class MessageSignalsTabView : UserControl
{
    public MessageSignalsTabView()
    {
        InitializeComponent();
    }

    private void Table_OnSignalActivated(SignalRowViewModel row)
    {
        if (DataContext is MessageDialogViewModel vm)
            vm.OpenSignal(row.Signal);
    }

    private void AddSignal_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is MessageDialogViewModel vm)
            vm.AddSignal();
    }

    private void RemoveSignal_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MessageDialogViewModel vm || vm.Message is null || vm.Main.SelectedSignal is null)
            return;
        var sig = vm.Main.SelectedSignal;
        if (!UiDialogs.Confirm(vm.Main, $"Delete signal '{sig.Name}' from message '{vm.Message.Name}'?"))
            return;
        vm.RemoveSignal();
    }
}
