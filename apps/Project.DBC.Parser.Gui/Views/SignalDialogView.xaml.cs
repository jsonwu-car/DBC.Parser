using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class SignalDialogView : UserControl
{
    public SignalDialogView()
    {
        InitializeComponent();
    }

    private void Tabs_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, Tabs) && DataContext is SignalDialogViewModel vm && Tabs.SelectedIndex >= 0)
            vm.TabIndex = Tabs.SelectedIndex;
    }
}
