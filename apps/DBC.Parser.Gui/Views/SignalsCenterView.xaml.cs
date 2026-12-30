using System.Windows.Controls;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.ViewModels;

namespace DBC.Parser.Gui.Views;

public partial class SignalsCenterView : UserControl
{
    public SignalsCenterView()
    {
        InitializeComponent();
    }

    private void Table_OnSignalActivated(ViewModels.SignalRowViewModel row)
    {
        if (DataContext is not MainViewModel vm)
            return;
        vm.SelectSignal(row.Message, row.Signal);
        vm.SigTab = SignalTab.Signal;
        vm.OpenSignalDialog(row.Message, row.Signal);
    }
}
