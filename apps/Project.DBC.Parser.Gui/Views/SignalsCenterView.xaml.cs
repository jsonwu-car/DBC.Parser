using System.Windows.Controls;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.ViewModels;

namespace Project.DBC.Parser.Gui.Views;

public partial class SignalsCenterView : UserControl
{
    public SignalsCenterView()
    {
        InitializeComponent();
    }

    private void Table_OnSignalActivated(SignalRowViewModel row)
    {
        if (DataContext is not MainViewModel vm)
            return;
        vm.SelectSignal(row.Message, row.Signal);
        vm.SigTab = SignalTab.Signal;
        vm.OpenSignalDialog(row.Message, row.Signal);
    }
}
