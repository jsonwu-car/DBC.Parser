using System.Windows.Controls;
using System.Windows.Input;
using DBC.Parser.Gui.ViewModels;

namespace DBC.Parser.Gui.Views;

public partial class MessagesCenterView : UserControl
{
    public MessagesCenterView()
    {
        InitializeComponent();
    }

    private void Grid_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;
        if (sender is DataGrid { SelectedItem: MessageRowViewModel row })
        {
            vm.SelectMessage(row.Message.Id, keepSignal: true);
            vm.MsgTab = Data.Enums.MessageTab.Definition;
            vm.OpenMessageDialog(row.Message, Data.Enums.MessageTab.Definition);
            e.Handled = true;
        }
    }
}
