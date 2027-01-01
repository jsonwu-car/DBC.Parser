using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class FindResultsDialogView : UserControl
{
    public FindResultsDialogView()
    {
        InitializeComponent();
    }

    private void ResultsGrid_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not FindResultsDialogViewModel vm)
            return;
        var item = FindItem(e.OriginalSource as DependencyObject);
        if (item is not null)
        {
            vm.GotoResult(item);
            e.Handled = true;
        }
    }

    private static FindResultItem? FindItem(DependencyObject? source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is FrameworkElement fe && fe.DataContext is FindResultItem item)
                return item;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
