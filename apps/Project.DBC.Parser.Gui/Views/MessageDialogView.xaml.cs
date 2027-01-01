using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class MessageDialogView : UserControl
{
    public MessageDialogView()
    {
        InitializeComponent();
    }

    private void Tabs_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, Tabs) && DataContext is MessageDialogViewModel vm && Tabs.SelectedIndex >= 0)
            vm.TabIndex = Tabs.SelectedIndex;
    }
}
