using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class AddSignalDialogView : UserControl
{
    public AddSignalDialogView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    private void ConfirmButton_OnClick(object sender, RoutedEventArgs e) =>
        (DataContext as AddSignalDialogViewModel)?.Confirm();

    private void CancelButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is AddSignalDialogViewModel vm)
            vm.Main.CloseDialog(vm);
    }
}
