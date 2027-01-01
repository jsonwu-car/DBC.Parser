using System.Windows.Controls;
using System.Windows.Input;
using Project.DBC.Parser.Gui.ViewModels;

namespace Project.DBC.Parser.Gui.Views;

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
            vm.MsgTab = MessageTab.Definition;
            vm.OpenMessageDialog(row.Message, MessageTab.Definition);
            e.Handled = true;
        }
    }
}
