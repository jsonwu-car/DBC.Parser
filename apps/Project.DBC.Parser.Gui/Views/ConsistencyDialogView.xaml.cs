using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Views;

public partial class ConsistencyDialogView : UserControl
{
    public ConsistencyDialogView()
    {
        InitializeComponent();
    }

    private void IssuesGrid_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not ConsistencyDialogViewModel vm)
            return;
        var row = FindIssueRow(e.OriginalSource as DependencyObject);
        if (row is not null)
        {
            vm.GotoIssue(row);
            e.Handled = true;
        }
    }

    private static IssueRowViewModel? FindIssueRow(DependencyObject? source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is FrameworkElement fe && fe.DataContext is IssueRowViewModel row)
                return row;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
