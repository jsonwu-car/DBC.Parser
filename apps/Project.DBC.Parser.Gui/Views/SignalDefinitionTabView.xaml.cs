using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class SignalDefinitionTabView : UserControl
{
    public SignalDefinitionTabView()
    {
        InitializeComponent();
    }

    private void CreateValueTable_OnClick(object sender, RoutedEventArgs e) =>
        (DataContext as SignalDialogViewModel)?.CreateValueTable();
}
