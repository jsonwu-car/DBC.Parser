using System.Windows.Controls;
using DBC.Parser.Gui.ViewModels;
using DBC.Parser.Gui.ViewModels.Dialogs;

namespace DBC.Parser.Gui.Views;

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
}
