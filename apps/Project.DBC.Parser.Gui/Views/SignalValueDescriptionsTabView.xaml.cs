using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class SignalValueDescriptionsTabView : UserControl
{
    public SignalValueDescriptionsTabView()
    {
        InitializeComponent();
    }

    private void ImportValueTable_OnClick(object sender, RoutedEventArgs e) =>
        (DataContext as SignalDialogViewModel)?.ImportValueTable();

    private void AddValueDesc_OnClick(object sender, RoutedEventArgs e) =>
        (DataContext as SignalDialogViewModel)?.AddValueDesc();

    private void RemoveValueDesc_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ValueDescRowViewModel row } && DataContext is SignalDialogViewModel vm)
            vm.RemoveValueDescription(row.Key);
    }
}
